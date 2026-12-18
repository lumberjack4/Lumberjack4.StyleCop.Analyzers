using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reports LSA1101: an empty property pattern, <c>{ }</c>, that doesn't say it's a null check. A pattern that names
/// the value is written <c>{ /* not null */ } name</c>; one that doesn't is written <c>not null</c>, and
/// <c>not { }</c> is written <c>null</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EmptyPropertyPatternAnalyzer : DiagnosticAnalyzer
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptors.EmptyPropertyPattern);

    #endregion Public Properties

    #region Public Methods

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzePattern, SyntaxKind.RecursivePattern);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reports an empty property pattern, with the text that should replace it.
    /// </summary>
    /// <param name="context">
    /// The recursive pattern being analyzed.
    /// </param>
    private static void AnalyzePattern(SyntaxNodeAnalysisContext context)
    {
        var pattern = (RecursivePatternSyntax)context.Node;

        // Only a bare { } qualifies: a type, a positional part, or any property inside the braces says what it checks.
        if (pattern.Type is not null || pattern.PositionalPatternClause is not null) { return; }

        if (pattern.PropertyPatternClause is not { Subpatterns.Count: 0 } clause) { return; }

        // A designation that is a discard names nothing, so the pattern is treated as unnamed.
        if (pattern.Designation is SingleVariableDesignationSyntax)
        {
            if (HasNotNullComment(clause)) { return; }

            Report(context, clause.Span, CommentedBraces, clause.ToString());
            return;
        }

        // not { } is a null check, and the whole not pattern becomes null.
        if (pattern.Parent is UnaryPatternSyntax unary && unary.OperatorToken.IsKind(SyntaxKind.NotKeyword))
        {
            Report(context, unary.Span, "null", unary.ToString());
            return;
        }

        Report(context, pattern.Span, "not null", pattern.ToString());
    }

    /// <summary>
    /// Determines whether a property pattern's braces hold the <c>/* not null */</c> comment.
    /// </summary>
    /// <param name="clause">
    /// The empty property pattern clause.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the braces hold the comment; otherwise, <see langword="false"/>.
    /// </returns>
    private static bool HasNotNullComment(PropertyPatternClauseSyntax clause)
    {
        var trivia = clause.OpenBraceToken.TrailingTrivia.Concat(clause.CloseBraceToken.LeadingTrivia);

        return trivia.Any(item => item.IsKind(SyntaxKind.MultiLineCommentTrivia) && item.ToString() == NotNullComment);
    }

    /// <summary>
    /// Reports a diagnostic that replaces a span with the corrected pattern.
    /// </summary>
    /// <param name="context">
    /// The pattern being analyzed.
    /// </param>
    /// <param name="span">
    /// The text to replace.
    /// </param>
    /// <param name="replacement">
    /// The corrected pattern.
    /// </param>
    /// <param name="original">
    /// The pattern as written, for the message.
    /// </param>
    private static void Report(SyntaxNodeAnalysisContext context, TextSpan span, string replacement, string original)
    {
        var location = Location.Create(context.Node.SyntaxTree, span);
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.EmptyPropertyPattern, location, FixProperties.Replace(span, replacement), replacement, original));
    }

    #endregion Private Methods

    #region Private Fields

    private const string NotNullComment  = "/* not null */";
    private const string CommentedBraces = "{ " + NotNullComment + " }";

    #endregion Private Fields
}
