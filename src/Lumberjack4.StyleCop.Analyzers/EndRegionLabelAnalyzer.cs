using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reports LSA1100: an <c>#endregion</c> that doesn't repeat its region's label (<c>#endregion Public Methods</c>
/// after <c>#region Public Methods</c>). Regions with no label are left alone.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EndRegionLabelAnalyzer : DiagnosticAnalyzer
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptors.EndRegionLabel);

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
    /// Checks every <c>#endregion</c> in a file against its <c>#region</c>.
    /// </summary>
    /// <param name="context">
    /// The file being analyzed.
    /// </param>
    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        // Directives aren't nodes in the tree, so walk them in order from the first.
        var root = context.Tree.GetRoot(context.CancellationToken);
        for (var directive = root.GetFirstDirective(); directive is not null; directive = directive.GetNextDirective())
        {
            if (directive is not EndRegionDirectiveTriviaSyntax endRegion) { continue; }

            // The compiler pairs each #endregion with its #region; an unpaired one is already a compiler error.
            var region = endRegion.GetRelatedDirectives().OfType<RegionDirectiveTriviaSyntax>().FirstOrDefault();
            var label  = region is null ? String.Empty : Label(region.EndOfDirectiveToken);
            if (label.Length == 0 || Label(endRegion.EndOfDirectiveToken) == label) { continue; }

            // Replace whatever follows the `endregion` keyword (spaces and any old label) with one space and the label.
            var span = TextSpan.FromBounds(endRegion.EndRegionKeyword.Span.End, endRegion.EndOfDirectiveToken.SpanStart);
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.EndRegionLabel, endRegion.GetLocation(), FixProperties.Replace(span, " " + label), label));
        }
    }

    /// <summary>
    /// Gets the label written after a <c>#region</c> or <c>#endregion</c>.
    /// </summary>
    /// <param name="endOfDirective">
    /// The directive's end token, which carries the label as leading trivia.
    /// </param>
    /// <returns>
    /// The label, trimmed, or an empty string when there is none.
    /// </returns>
    private static string Label(SyntaxToken endOfDirective)
    {
        var message = endOfDirective.LeadingTrivia.FirstOrDefault(item => item.IsKind(SyntaxKind.PreprocessingMessageTrivia));

        return message.ToString().Trim();
    }

    #endregion Private Methods
}
