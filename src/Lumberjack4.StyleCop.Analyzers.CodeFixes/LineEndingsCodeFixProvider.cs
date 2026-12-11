using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers.CodeFixes;

/// <summary>
/// Fixes LSA1401 by rewriting every line break in the file as the one <c>end_of_line</c> asks for. The analyzer reports
/// once per file, so one fix corrects the whole file, and Fix All simply repeats it per file.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(LineEndingsCodeFixProvider))]
public sealed class LineEndingsCodeFixProvider : CodeFixProvider
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = ImmutableArray.Create(DiagnosticIds.LineEndings);

    #endregion Public Properties

    #region Public Methods

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => FixAllProvider.Create((_, document, diagnostics) => FixAllAsync(document, diagnostics));

    /// <inheritdoc/>
    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        foreach (var diagnostic in context.Diagnostics)
        {
            var action = CodeAction.Create("Fix the line endings", cancellationToken => FixAsync(context.Document, diagnostic, cancellationToken), DiagnosticIds.LineEndings);
            context.RegisterCodeFix(action, diagnostic);
        }

        return Task.CompletedTask;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Fixes one document for Fix All. The rule reports once per file, so the first diagnostic is the only one.
    /// </summary>
    /// <param name="document">
    /// The document.
    /// </param>
    /// <param name="diagnostics">
    /// The document's diagnostics for this rule.
    /// </param>
    /// <returns>
    /// The fixed document.
    /// </returns>
    private static async Task<Document?> FixAllAsync(Document document, ImmutableArray<Diagnostic> diagnostics)
    {
        return await FixAsync(document, diagnostics[0], CancellationToken.None).ConfigureAwait(false);
    }

    /// <summary>
    /// Rewrites every line break in a document.
    /// </summary>
    /// <param name="document">
    /// The document.
    /// </param>
    /// <param name="diagnostic">
    /// The diagnostic, which carries the line break to use.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the fix.
    /// </param>
    /// <returns>
    /// The document with consistent line endings.
    /// </returns>
    private static async Task<Document> FixAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
    {
        if (!diagnostic.Properties.TryGetValue(FixProperties.NewLine, out var newLine) || newLine is null) { return document; }

        // Rebuild the text line by line, keeping the encoding so the byte order mark (LSA1400's business) is untouched.
        var text    = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        var builder = new StringBuilder(text.Length + text.Lines.Count);
        foreach (var line in text.Lines)
        {
            builder.Append(text.ToString(line.Span));
            if (line.EndIncludingLineBreak > line.End) { builder.Append(newLine); }
        }

        return document.WithText(SourceText.From(builder.ToString(), text.Encoding, text.ChecksumAlgorithm));
    }

    #endregion Private Methods
}
