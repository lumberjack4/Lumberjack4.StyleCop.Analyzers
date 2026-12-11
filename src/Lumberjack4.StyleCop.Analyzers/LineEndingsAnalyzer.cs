using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reports LSA1401: lines that don't end with the .editorconfig's <c>end_of_line</c> (<c>crlf</c> by default,
/// <c>lf</c> or <c>cr</c>). It reports once per file, on the first wrong line, with the count, because a file with one
/// wrong line ending usually has hundreds; the fix corrects them all at once.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LineEndingsAnalyzer : DiagnosticAnalyzer
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptors.LineEndings);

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

    #region Internal Methods

    /// <summary>
    /// Gets the line break an <c>end_of_line</c> setting asks for.
    /// </summary>
    /// <param name="setting">
    /// The setting's value.
    /// </param>
    /// <returns>
    /// <c>\r\n</c>, <c>\n</c> or <c>\r</c>, or <see langword="null"/> for a value the rule doesn't know.
    /// </returns>
    internal static string? NewLineFor(string setting) => setting switch
    {
        "crlf" => "\r\n",
        "lf"   => "\n",
        "cr"   => "\r",
        _      => null,
    };

    #endregion Internal Methods

    #region Private Methods

    /// <summary>
    /// Counts the lines in a file that end with the wrong line break, and reports the first.
    /// </summary>
    /// <param name="context">
    /// The file being analyzed.
    /// </param>
    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        // An unknown end_of_line value is a typo; check nothing rather than guess.
        var setting = EditorConfigSettings.GetValue(context.Options, context.Tree, EditorConfigSettings.EndOfLine) ?? EditorConfigSettings.DefaultEndOfLine;
        var newLine = NewLineFor(setting);
        if (newLine is null) { return; }

        // Compare each line's break (the last line has none) with the one the setting asks for.
        var text      = context.Tree.GetText(context.CancellationToken);
        var wrong     = 0;
        var firstLine = default(TextLine);
        foreach (var line in text.Lines)
        {
            var breakLength = line.EndIncludingLineBreak - line.End;
            if (breakLength == 0 || text.ToString(new TextSpan(line.End, breakLength)) == newLine) { continue; }

            if (wrong == 0) { firstLine = line; }

            wrong++;
        }

        if (wrong == 0) { return; }

        var location   = Location.Create(context.Tree, firstLine.Span);
        var properties = ImmutableDictionary<string, string?>.Empty.Add(FixProperties.NewLine, newLine);
        var count      = wrong.ToString(CultureInfo.InvariantCulture);
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.LineEndings, location, properties, count, setting.ToUpperInvariant(), setting));
    }

    #endregion Private Methods
}
