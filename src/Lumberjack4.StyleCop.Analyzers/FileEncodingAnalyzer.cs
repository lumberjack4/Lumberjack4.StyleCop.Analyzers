using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reports LSA1400: a UTF-8 file whose byte order mark doesn't match the .editorconfig's <c>charset</c>.
/// <c>utf-8-bom</c>, the default, needs a byte order mark; <c>utf-8</c> must not have one. Any other charset is left
/// alone. The compiler records how it decoded each file, so the check costs nothing. Inside Visual Studio the rule is
/// skipped, because Visual Studio gives analyzers its own guess at a file's encoding rather than what the compiler
/// read: it can claim a byte order mark that the file doesn't have.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FileEncodingAnalyzer : DiagnosticAnalyzer
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptors.FileEncoding);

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
    /// Compares a file's byte order mark with its <c>charset</c> setting.
    /// </summary>
    /// <param name="context">
    /// The file being analyzed.
    /// </param>
    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        // Visual Studio's encoding can't be trusted, so only command-line builds, and any pre-commit hooks, judge a
        // file.
        if (EditorConfigSettings.IsInsideVisualStudio(context.Options)) { return; }

        // Only the two UTF-8 settings say anything about a byte order mark.
        var charset = EditorConfigSettings.GetValue(context.Options, context.Tree, EditorConfigSettings.Charset) ?? EditorConfigSettings.DefaultCharset;
        if (charset != "utf-8" && charset != "utf-8-bom") { return; }

        // A file that wasn't decoded as UTF-8 (or whose encoding wasn't recorded, as for generated text) can't be judged.
        var encoding = context.Tree.Encoding;
        if (encoding is null || !String.Equals(encoding.WebName, "utf-8", StringComparison.OrdinalIgnoreCase)) { return; }

        // The decoder's preamble is the byte order mark it found, if any.
        var wantsMark = charset == "utf-8-bom";
        var hasMark   = encoding.GetPreamble().Length > 0;
        if (hasMark == wantsMark) { return; }

        var location   = Location.Create(context.Tree, new TextSpan(0, 0));
        var properties = ImmutableDictionary<string, string?>.Empty.Add(FixProperties.ByteOrderMark, wantsMark ? "true" : "false");
        var wanted     = wantsMark ? "UTF-8 with a byte order mark" : "UTF-8 without a byte order mark";
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.FileEncoding, location, properties, wanted, charset));
    }

    #endregion Private Methods
}
