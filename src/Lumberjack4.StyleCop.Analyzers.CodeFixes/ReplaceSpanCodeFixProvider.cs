using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers.CodeFixes;

/// <summary>
/// Fixes the rules whose analyzer already worked out the corrected text: LSA1000 (spread spacing), LSA1001 (alignment),
/// LSA1100 (<c>#endregion</c> labels), LSA1101 (empty property patterns), LSA1500 (single-statement bodies), LSA1502
/// (field group spacing), LSA1601 (sentence spacing) and LSA1602 (documentation tag layout). Each diagnostic carries
/// the span to replace and its replacement (see <see cref="FixProperties"/>), so the fix is a plain text edit. Fix All
/// uses the batch fixer, which merges the edits; they never overlap within one rule.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ReplaceSpanCodeFixProvider))]
public sealed class ReplaceSpanCodeFixProvider : CodeFixProvider
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
    [
        DiagnosticIds.SpreadElementSpacing,
        DiagnosticIds.Alignment,
        DiagnosticIds.EndRegionLabel,
        DiagnosticIds.EmptyPropertyPattern,
        DiagnosticIds.SingleStatementBody,
        DiagnosticIds.FieldGroupSpacing,
        DiagnosticIds.SentenceSpacing,
        DiagnosticIds.DocTagLayout,
    ];

    #endregion Public Properties

    #region Public Methods

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        foreach (var diagnostic in context.Diagnostics)
        {
            // A diagnostic without a replacement came from an older version of the analyzers; offer nothing for it.
            if (!FixProperties.TryGetReplacement(diagnostic, out var span, out var replacement)) { continue; }

            var action = CodeAction.Create(Title(diagnostic.Id), cancellationToken => ReplaceAsync(context.Document, span, replacement, cancellationToken), diagnostic.Id);
            context.RegisterCodeFix(action, diagnostic);
        }

        return Task.CompletedTask;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets the light bulb title for a rule's fix.
    /// </summary>
    /// <param name="id">
    /// The rule's ID.
    /// </param>
    /// <returns>
    /// The title.
    /// </returns>
    private static string Title(string id) => id switch
    {
        DiagnosticIds.SpreadElementSpacing => "Remove the space after '..'",
        DiagnosticIds.Alignment            => "Line up with the neighbouring lines",
        DiagnosticIds.EmptyPropertyPattern => "Write the null check out",
        DiagnosticIds.SingleStatementBody  => "Put the body on the condition's line",
        DiagnosticIds.FieldGroupSpacing    => "Add a blank line between the field groups",
        DiagnosticIds.SentenceSpacing      => "Use one space after the sentence",
        DiagnosticIds.DocTagLayout         => "Lay out the tag's content",
        _                                  => "Repeat the region's label",
    };

    /// <summary>
    /// Replaces one span of a document's text.
    /// </summary>
    /// <param name="document">
    /// The document.
    /// </param>
    /// <param name="span">
    /// The text to replace.
    /// </param>
    /// <param name="replacement">
    /// The text to put in its place.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the fix.
    /// </param>
    /// <returns>
    /// The document with the replacement made.
    /// </returns>
    private static async Task<Document> ReplaceAsync(Document document, TextSpan span, string replacement, CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);

        return document.WithText(text.WithChanges(new TextChange(span, replacement)));
    }

    #endregion Private Methods
}
