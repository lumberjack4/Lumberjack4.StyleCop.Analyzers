using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reports LSA1601: two or more spaces after the end of a sentence in a comment (<c>//</c>, <c>/* */</c>) or in
/// documentation (<c>///</c>, <c>/** */</c>). The fix leaves one space.
/// <para>
/// Comments often hold code, where <c>?</c> and <c>!</c> are operators (<c>a ? b : c</c>, <c>value!</c>,
/// <c>item?.Name</c>), so a gap only counts as one between sentences when it looks like one on both sides. Before it:
/// <c>.</c>, <c>?</c> or <c>!</c> directly after a word, a closing bracket or quote, or a tag, optionally followed by
/// closing quotes or brackets; a <c>.</c> straight after <c>?</c> or <c>!</c> is member access, never a sentence end.
/// After it: something that can start a sentence (a capital letter, a digit, a tag, an opening quote or bracket, or a
/// backtick). Code marked as code is skipped entirely: <c>&lt;c&gt;</c> and <c>&lt;code&gt;</c> elements, XML
/// attributes, CDATA sections, and backtick spans.
/// </para>
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SentenceSpacingAnalyzer : DiagnosticAnalyzer
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptors.SentenceSpacing);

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
    /// Checks every comment and documentation comment in a file.
    /// </summary>
    /// <param name="context">
    /// The file being analyzed.
    /// </param>
    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        var root = context.Tree.GetRoot(context.CancellationToken);

        // Comments are trivia. Documentation comments are structured trivia, but the trivia itself spans the whole
        // comment, so the same text scan covers both; the structure only tells us where the code inside it is.
        foreach (var trivia in root.DescendantTrivia())
        {
            if (!IsComment(trivia)) { continue; }

            var code = CodeSpans(trivia);
            foreach (var spaces in WideSentenceGaps(trivia.ToFullString(), trivia.FullSpan.Start))
            {
                if (code.Any(span => span.Contains(spaces.Start))) { continue; }

                var count    = spaces.Length.ToString(CultureInfo.InvariantCulture);
                var location = Location.Create(context.Tree, spaces);
                context.ReportDiagnostic(Diagnostic.Create(Descriptors.SentenceSpacing, location, FixProperties.Replace(spaces, " "), count));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether a piece of trivia is a comment of any kind.
    /// </summary>
    /// <param name="trivia">
    /// The trivia.
    /// </param>
    /// <returns>
    /// <see langword="true"/> for a <c>//</c>, <c>/* */</c>, <c>///</c> or <c>/** */</c> comment; otherwise
    /// <see langword="false"/>.
    /// </returns>
    private static bool IsComment(SyntaxTrivia trivia) => trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
                                                          || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
                                                          || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                                                          || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia);

    /// <summary>
    /// Finds the parts of a documentation comment that hold code rather than prose: <c>&lt;c&gt;</c> and
    /// <c>&lt;code&gt;</c> elements, and attribute values such as <c>cref</c>.
    /// </summary>
    /// <param name="trivia">
    /// The comment.
    /// </param>
    /// <returns>
    /// The code's spans in the file; none for a plain comment.
    /// </returns>
    private static List<TextSpan> CodeSpans(SyntaxTrivia trivia)
    {
        var spans = new List<TextSpan>();
        if (trivia.GetStructure() is not DocumentationCommentTriviaSyntax documentation) { return spans; }

        foreach (var node in documentation.DescendantNodes())
        {
            var isCode = node is XmlElementSyntax element && element.StartTag.Name.LocalName.ValueText is "c" or "code";
            if (isCode || node is XmlAttributeSyntax || node is XmlCDataSectionSyntax) { spans.Add(node.Span); }
        }

        return spans;
    }

    /// <summary>
    /// Finds every run of two or more spaces or tabs that follows the end of a sentence, in a comment's text.
    /// </summary>
    /// <param name="text">
    /// The comment's text.
    /// </param>
    /// <param name="offset">
    /// Where the comment starts in the file.
    /// </param>
    /// <returns>
    /// The runs' spans in the file.
    /// </returns>
    private static IEnumerable<TextSpan> WideSentenceGaps(string text, int offset)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (!IsSentenceEnd(text, index)) { continue; }

            // A sentence may close a quotation or a bracket before the gap: `(see §9).` or `"Done."`.
            var gapStart = index + 1;
            while (gapStart < text.Length && IsCloser(text[gapStart])) { gapStart++; }

            var gapEnd = gapStart;
            while (gapEnd < text.Length && text[gapEnd] is ' ' or '\t') { gapEnd++; }

            // The next sentence must start right after the gap. That leaves out spaces at the end of a line (trailing
            // whitespace) and gaps before lower-case words, which follow abbreviations (`e.g.`) and operators in code.
            var isGap = gapEnd - gapStart >= 2 && gapEnd < text.Length && StartsSentence(text[gapEnd]);
            if (isGap && !InBackticks(text, index)) { yield return new TextSpan(offset + gapStart, gapEnd - gapStart); }

            index = gapEnd - 1;
        }
    }

    /// <summary>
    /// Gets a value indicating whether a character ends a sentence: a <c>.</c>, <c>?</c> or <c>!</c> that directly
    /// follows a word, a closing bracket or quote, or a tag. That leaves out operators in code, which follow a space
    /// (<c>a ? b</c>) or start an expression (<c>!flag</c>), and the <c>.</c> of <c>item?.Name</c> and <c>value!.Name</c>.
    /// </summary>
    /// <param name="text">
    /// The comment's text.
    /// </param>
    /// <param name="index">
    /// The character's position.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the character ends a sentence; otherwise <see langword="false"/>.
    /// </returns>
    private static bool IsSentenceEnd(string text, int index)
    {
        var character = text[index];
        if (character is not '.' and not '?' and not '!' || index == 0) { return false; }

        // `?.` and `!.` are member access, not the end of a question or an exclamation.
        var previous = text[index - 1];
        if (character == '.' && previous is '?' or '!') { return false; }

        // An ellipsis (`...`) or `?!` still ends a sentence, so a sentence end may follow another one.
        return Char.IsLetterOrDigit(previous) || IsCloser(previous) || previous is '`' or '>' or '.' or '?' or '!';
    }

    /// <summary>
    /// Gets a value indicating whether a character can start a sentence.
    /// </summary>
    /// <param name="character">
    /// The character after the gap.
    /// </param>
    /// <returns>
    /// <see langword="true"/> for a capital letter, a digit, a tag, an opening quote or bracket, or a backtick;
    /// otherwise <see langword="false"/>.
    /// </returns>
    private static bool StartsSentence(char character) => Char.IsUpper(character)
                                                          || Char.IsDigit(character)
                                                          || character is '<' or '(' or '[' or '"' or '\'' or '`' or '\u2018' or '\u201C';

    /// <summary>
    /// Gets a value indicating whether a character can close a sentence after its final punctuation.
    /// </summary>
    /// <param name="character">
    /// The character.
    /// </param>
    /// <returns>
    /// <see langword="true"/> for closing quotes and brackets; otherwise <see langword="false"/>.
    /// </returns>
    private static bool IsCloser(char character) => character is '"' or '\'' or ')' or ']' or '\u2019' or '\u201D';

    /// <summary>
    /// Gets a value indicating whether a position sits inside a backtick code span on its line, as in
    /// <c>// `a.  b`</c>.
    /// </summary>
    /// <param name="text">
    /// The comment's text.
    /// </param>
    /// <param name="index">
    /// The position.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if an odd number of backticks precede it on its line; otherwise <see langword="false"/>.
    /// </returns>
    private static bool InBackticks(string text, int index)
    {
        var lineStart = text.LastIndexOf('\n', Math.Max(index - 1, 0)) + 1;
        var backticks = 0;
        for (var position = lineStart; position < index; position++)
        {
            if (text[position] == '`') { backticks++; }
        }

        return backticks % 2 == 1;
    }

    #endregion Private Methods
}
