using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reports LSA1501 for a line of code longer than <c>max_line_length</c>, and LSA1600 for a documentation comment line
/// (<c>///</c>) longer than <c>lsa_doc_comment_max_line_length</c>. Neither has an automatic fix: where to break a line
/// is a judgement call.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LineLengthAnalyzer : DiagnosticAnalyzer
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptors.LineLength, Descriptors.DocCommentLineLength);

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
    /// Reports every line in a file that passes its limit.
    /// </summary>
    /// <param name="context">
    /// The file being analyzed.
    /// </param>
    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        // Each project chooses its own limits in .editorconfig; the house style's are the defaults.
        var options   = context.Options;
        var codeLimit = EditorConfigSettings.GetLimit(options, context.Tree, EditorConfigSettings.MaxLineLength, EditorConfigSettings.DefaultMaxLineLength);
        var docLimit  = EditorConfigSettings.GetLimit(options, context.Tree, EditorConfigSettings.DocCommentMaxLineLength, EditorConfigSettings.DefaultDocCommentMaxLineLength);
        var text      = context.Tree.GetText(context.CancellationToken);
        foreach (var line in text.Lines)
        {
            // A documentation comment line is one whose first non-blank characters are `///`.
            var length     = line.Span.Length;
            var isDoc      = IsDocCommentLine(text, line);
            var limit      = isDoc ? docLimit : codeLimit;
            var descriptor = isDoc ? Descriptors.DocCommentLineLength : Descriptors.LineLength;
            if (length <= limit) { continue; }

            // Underline only the part past the limit, so the squiggle shows where the line should have ended.
            var location = Location.Create(context.Tree, TextSpan.FromBounds(line.Start + limit, line.End));
            context.ReportDiagnostic(Diagnostic.Create(descriptor, location, length.ToString(CultureInfo.InvariantCulture), limit.ToString(CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>
    /// Tells whether a line is a documentation comment line.
    /// </summary>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="line">
    /// The line.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the line's first non-blank characters are <c>///</c>; otherwise
    /// <see langword="false"/>.
    /// </returns>
    private static bool IsDocCommentLine(SourceText text, TextLine line)
    {
        var position = line.Start;
        while (position < line.End && (text[position] == ' ' || text[position] == '\t')) { position++; }

        return position + 3 <= line.End && text[position] == '/' && text[position + 1] == '/' && text[position + 2] == '/';
    }

    #endregion Private Methods
}
