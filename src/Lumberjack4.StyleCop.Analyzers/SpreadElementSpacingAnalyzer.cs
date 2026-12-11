using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reports LSA1000: a spread element's <c>..</c> followed by whitespace (<c>[.. cards]</c> instead of
/// <c>[..cards]</c>). No .editorconfig setting controls this spacing, and Visual Studio's formatter always inserts the
/// space, so this rule and its fix take it out again.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SpreadElementSpacingAnalyzer : DiagnosticAnalyzer
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptors.SpreadElementSpacing);

    #endregion Public Properties

    #region Public Methods

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeSpread, SyntaxKind.SpreadElement);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reports a spread element whose <c>..</c> is followed by spaces.
    /// </summary>
    /// <param name="context">
    /// The spread element being analyzed.
    /// </param>
    private static void AnalyzeSpread(SyntaxNodeAnalysisContext context)
    {
        // Everything between `..` and the expression is the operator's trailing trivia.
        var trivia = ((SpreadElementSyntax)context.Node).OperatorToken.TrailingTrivia;

        // Only plain spaces are removed: a line break or comment after `..` is unusual enough to leave to a person.
        if (trivia.Count == 0 || trivia.Any(item => !item.IsKind(SyntaxKind.WhitespaceTrivia))) { return; }

        var location = Location.Create(context.Node.SyntaxTree, trivia.Span);
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.SpreadElementSpacing, location, FixProperties.Replace(trivia.Span, string.Empty)));
    }

    #endregion Private Methods
}
