using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reports LSA1602: a top-level documentation tag whose content isn't laid out as configured. In the <c>multiline</c>
/// layout, the opening tag, the content and the closing tag each sit on their own lines. In the <c>inline</c> layout,
/// the content starts right after the opening tag and the closing tag follows right after it, wrapping across lines
/// only where the documentation line limit (LSA1600) requires.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DocTagLayoutAnalyzer : DiagnosticAnalyzer
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptors.DocTagLayout);

    #endregion Public Properties

    #region Public Methods

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(AnalyzeTree);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Checks every top-level tag of every documentation comment in a file.
    /// </summary>
    /// <param name="context">
    /// The file being analyzed.
    /// </param>
    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        var root = context.Tree.GetRoot(context.CancellationToken);
        var text = context.Tree.GetText(context.CancellationToken);

        var layout    = EditorConfigSettings.GetValue(context.Options, context.Tree, EditorConfigSettings.DocTagLayout) == Inline ? Inline : Multiline;
        var multiline = ReadTags(context, EditorConfigSettings.DocTagMultilineTags);
        var inline    = ReadTags(context, EditorConfigSettings.DocTagInlineTags);

        foreach (var trivia in root.DescendantTrivia().Where(trivia => trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)))
        {
            if (trivia.GetStructure() is not DocumentationCommentTriviaSyntax documentation) { continue; }

            foreach (var element in documentation.Content.OfType<XmlElementSyntax>())
            {
                var tagLayout = LayoutOf(element.StartTag.Name.ToString(), layout, multiline, inline);
                if (tagLayout is null) { continue; }

                Analyze(context, text, element, tagLayout);
            }
        }
    }

    /// <summary>
    /// Reports a tag whose content isn't laid out as its layout requires, with the corrected text between the tags.
    /// </summary>
    /// <param name="context">
    /// The file being analyzed.
    /// </param>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="element">
    /// The top-level tag.
    /// </param>
    /// <param name="layout">
    /// The tag's layout, <c>multiline</c> or <c>inline</c>.
    /// </param>
    private static void Analyze(SyntaxTreeAnalysisContext context, SourceText text, XmlElementSyntax element, string layout)
    {
        var inside = TextSpan.FromBounds(element.StartTag.Span.End, element.EndTag.SpanStart);
        var start  = SkipForward(text, inside.Start, inside.End);
        var end    = SkipBackward(text, inside.End, start);

        // An empty tag has nothing to lay out.
        if (start >= end) { return; }

        var content = text.ToString(TextSpan.FromBounds(start, end));
        string replacement;

        if (layout == Inline)
        {
            if (start == inside.Start && end == inside.End) { return; }

            // Joining the lines can make one too long; LSA1600 reports that, and the content is wrapped by hand.
            replacement = content;
        }
        else
        {
            var opensAlone  = LineOf(text, start) != LineOf(text, inside.Start);
            var closesAlone = LineOf(text, end)   != LineOf(text, inside.End);
            if (opensAlone && closesAlone) { return; }

            // Each new line repeats the opening tag's line up to and including its "/// ".
            var tagLine = text.Lines.GetLineFromPosition(element.SpanStart);
            var prefix  = text.ToString(TextSpan.FromBounds(tagLine.Start, element.SpanStart));
            var newLine = text.ToString(TextSpan.FromBounds(tagLine.End, tagLine.EndIncludingLineBreak));

            // The opening tag's line always ends in a line break, because a declaration follows the comment.
            if (newLine.Length == 0) { return; }

            replacement = newLine + prefix + content + newLine + prefix;
        }

        var location = Location.Create(context.Tree, element.StartTag.Span);
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.DocTagLayout, location, FixProperties.Replace(inside, replacement), element.StartTag.Name.ToString(), layout == Inline ? InlineMessage : MultilineMessage));
    }

    /// <summary>
    /// Gets the layout a tag must follow.
    /// </summary>
    /// <param name="name">
    /// The tag's name.
    /// </param>
    /// <param name="layout">
    /// The layout from <c>lsa_doc_comment_tag_layout</c>.
    /// </param>
    /// <param name="multiline">
    /// The tags from <c>lsa_doc_comment_multiline_tags</c>.
    /// </param>
    /// <param name="inline">
    /// The tags from <c>lsa_doc_comment_inline_tags</c>.
    /// </param>
    /// <returns>
    /// <c>multiline</c> or <c>inline</c>, or <see langword="null"/> for a tag the rule doesn't check: one in neither
    /// list that isn't a standard top-level tag.
    /// </returns>
    private static string? LayoutOf(string name, string layout, HashSet<string> multiline, HashSet<string> inline)
    {
        if (multiline.Contains(name)) { return Multiline; }

        if (inline.Contains(name)) { return Inline; }

        return RootTags.Contains(name) ? layout : null;
    }

    /// <summary>
    /// Gets the line number of a position.
    /// </summary>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="position">
    /// The position.
    /// </param>
    /// <returns>
    /// The zero-based line number.
    /// </returns>
    private static int LineOf(SourceText text, int position) => text.Lines.GetLineFromPosition(position).LineNumber;

    /// <summary>
    /// Reads a comma-separated list of tag names from the .editorconfig.
    /// </summary>
    /// <param name="context">
    /// The file being analyzed.
    /// </param>
    /// <param name="key">
    /// The setting's key.
    /// </param>
    /// <returns>
    /// The tag names, or an empty set when the setting is missing.
    /// </returns>
    private static HashSet<string> ReadTags(SyntaxTreeAnalysisContext context, string key)
    {
        var value = EditorConfigSettings.GetValue(context.Options, context.Tree, key);
        if (value is null) { return []; }

        return [..value.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries)];
    }

    /// <summary>
    /// Finds the first position of a tag's content, past whitespace, line breaks and each line's <c>///</c>.
    /// </summary>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="position">
    /// The position just after the opening tag.
    /// </param>
    /// <param name="limit">
    /// The position of the closing tag.
    /// </param>
    /// <returns>
    /// The position of the content's first character, or <paramref name="limit"/> when the tag is empty.
    /// </returns>
    private static int SkipForward(SourceText text, int position, int limit)
    {
        while (position < limit)
        {
            if (Char.IsWhiteSpace(text[position])) { position++; }
            else if (IsExterior(text, position, limit)) { position += 3; }
            else { break; }
        }

        return position;
    }

    /// <summary>
    /// Finds the position just past the last character of a tag's content, before whitespace, line breaks and each
    /// line's <c>///</c>.
    /// </summary>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="position">
    /// The position of the closing tag.
    /// </param>
    /// <param name="limit">
    /// The content's first position.
    /// </param>
    /// <returns>
    /// The position just past the content's last character.
    /// </returns>
    private static int SkipBackward(SourceText text, int position, int limit)
    {
        while (position > limit)
        {
            if (Char.IsWhiteSpace(text[position - 1])) { position--; }
            else if (position - 3 >= limit && IsExterior(text, position - 3, position)) { position -= 3; }
            else { break; }
        }

        return position;
    }

    /// <summary>
    /// Determines whether a position starts a line's <c>///</c>: three slashes with only whitespace before them on the
    /// line.
    /// </summary>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="position">
    /// The position.
    /// </param>
    /// <param name="limit">
    /// The end of the text being scanned.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the position starts the line's <c>///</c>; otherwise, <see langword="false"/>.
    /// </returns>
    private static bool IsExterior(SourceText text, int position, int limit)
    {
        if (position + 3 > limit || text.ToString(new TextSpan(position, 3)) != "///") { return false; }

        var line = text.Lines.GetLineFromPosition(position);

        return String.IsNullOrWhiteSpace(text.ToString(TextSpan.FromBounds(line.Start, position)));
    }

    #endregion Private Methods

    #region Private Fields

    private const string Multiline        = "multiline";
    private const string Inline           = "inline";
    private const string MultilineMessage = "on its own lines, between the opening and closing tags";
    private const string InlineMessage    = "inline, right after the opening tag and right before the closing tag";

    private static readonly ImmutableHashSet<string> RootTags = ImmutableHashSet.Create("summary", "param", "typeparam", "returns", "value", "exception", "remarks", "example");

    #endregion Private Fields
}
