using System.Collections.Immutable;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers.CodeFixes;

/// <summary>
/// Fixes LSA1400 by giving the document a UTF-8 encoding with or without a byte order mark. The text doesn't change,
/// only how it's saved: <c>dotnet format</c> writes the file with the new encoding. Visual Studio keeps its own idea of
/// an open file's encoding, so there the fix may not take; File, Save As, Encoding does the same job.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(FileEncodingCodeFixProvider))]
public sealed class FileEncodingCodeFixProvider : CodeFixProvider
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = ImmutableArray.Create(DiagnosticIds.FileEncoding);

    #endregion Public Properties

    #region Public Methods

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => FixAllProvider.Create((_, document, diagnostics) => FixAllAsync(document, diagnostics));

    /// <inheritdoc/>
    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        foreach (var diagnostic in context.Diagnostics)
        {
            var title  = "Fix the file's byte order mark";
            var action = CodeAction.Create(title, cancellationToken => FixAsync(context.Document, diagnostic, cancellationToken), DiagnosticIds.FileEncoding);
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
    /// Gives a document the UTF-8 encoding the diagnostic asks for.
    /// </summary>
    /// <param name="document">
    /// The document.
    /// </param>
    /// <param name="diagnostic">
    /// The diagnostic, which says whether a byte order mark is wanted.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the fix.
    /// </param>
    /// <returns>
    /// The document with its new encoding.
    /// </returns>
    private static async Task<Document> FixAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
    {
        var wantsMark = diagnostic.Properties.TryGetValue(FixProperties.ByteOrderMark, out var value) && value == "true";
        var text      = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);

        return document.WithText(SourceText.From(text.ToString(), new UTF8Encoding(wantsMark), text.ChecksumAlgorithm));
    }

    #endregion Private Methods
}
