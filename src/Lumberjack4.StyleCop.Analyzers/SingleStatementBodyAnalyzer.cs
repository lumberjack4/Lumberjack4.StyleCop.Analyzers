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
/// Reports LSA1500: a body of one simple statement spread over several lines, when it would fit on its condition's
/// line inside braces (<c>if (index is null) { return null; }</c>). Covers <c>if</c>, <c>else</c>, <c>for</c>,
/// <c>foreach</c>, <c>while</c>, <c>using</c>, <c>lock</c> and <c>fixed</c>. A body is left alone when the one-line
/// form would pass <c>max_line_length</c>, when it holds a comment, or when its statement is itself a block statement
/// such as a nested <c>if</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SingleStatementBodyAnalyzer : DiagnosticAnalyzer
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptors.SingleStatementBody);

    #endregion Public Properties

    #region Public Methods

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(
            AnalyzeBody,
            SyntaxKind.IfStatement,
            SyntaxKind.ElseClause,
            SyntaxKind.ForStatement,
            SyntaxKind.ForEachStatement,
            SyntaxKind.ForEachVariableStatement,
            SyntaxKind.WhileStatement,
            SyntaxKind.UsingStatement,
            SyntaxKind.LockStatement,
            SyntaxKind.FixedStatement);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reports a single-statement body that should sit on its condition's line.
    /// </summary>
    /// <param name="context">
    /// The statement or <c>else</c> clause being analyzed.
    /// </param>
    private static void AnalyzeBody(SyntaxNodeAnalysisContext context)
    {
        // Find the token the body follows (the condition's `)`, or `else`) and the body itself. An `else if` is handled
        // as the inner `if`.
        (SyntaxToken Header, StatementSyntax? Body) parts = context.Node switch
        {
            IfStatementSyntax node                                             => (node.CloseParenToken, node.Statement),
            ElseClauseSyntax node when node.Statement is not IfStatementSyntax => (node.ElseKeyword, node.Statement),
            ForStatementSyntax node                                            => (node.CloseParenToken, node.Statement),
            CommonForEachStatementSyntax node                                  => (node.CloseParenToken, node.Statement),
            WhileStatementSyntax node                                          => (node.CloseParenToken, node.Statement),
            UsingStatementSyntax node                                          => (node.CloseParenToken, node.Statement),
            LockStatementSyntax node                                           => (node.CloseParenToken, node.Statement),
            FixedStatementSyntax node                                          => (node.CloseParenToken, node.Statement),
            _                                                                  => (default, null),
        };

        // Only a braced body holding exactly one simple statement qualifies, with no comments to lose.
        if (parts.Body is not BlockSyntax block || block.Statements.Count != 1) { return; }

        var statement = block.Statements[0];
        if (!IsSimple(statement) || HasComments(parts.Header, block, statement)) { return; }

        // A statement that already spans lines (a long call, a lambda) stays as a normal block.
        var statementText = statement.ToString();
        if (statementText.IndexOfAny(LineBreaks) >= 0) { return; }

        // Already on one line: the closing brace sits on the condition's line.
        var text       = context.Node.SyntaxTree.GetText(context.CancellationToken);
        var headerLine = text.Lines.GetLineFromPosition(parts.Header.Span.End);
        var closeBrace = block.CloseBraceToken;
        if (closeBrace.Span.End <= headerLine.End) { return; }

        // Measure the joined line, including anything that follows the closing brace on its own line, and leave the
        // block alone if that would pass the limit (the house style keeps a normal Allman block then).
        var replacement = $" {{ {statementText} }}";
        var closeLine   = text.Lines.GetLineFromPosition(closeBrace.Span.End);
        var joined      = (parts.Header.Span.End - headerLine.Start) + replacement.Length + (closeLine.End - closeBrace.Span.End);
        var limit       = EditorConfigSettings.GetLimit(context.Options, context.Node.SyntaxTree, EditorConfigSettings.MaxLineLength, EditorConfigSettings.DefaultMaxLineLength);
        if (joined > limit) { return; }

        var span = TextSpan.FromBounds(parts.Header.Span.End, closeBrace.Span.End);
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.SingleStatementBody, block.OpenBraceToken.GetLocation(), FixProperties.Replace(span, replacement)));
    }

    /// <summary>
    /// Tells whether a statement is simple enough to share its condition's line.
    /// </summary>
    /// <param name="statement">
    /// The body's only statement.
    /// </param>
    /// <returns>
    /// <see langword="false"/> for statements that have bodies of their own (a nested <c>if</c>, a loop, a block,
    /// <c>try</c>, <c>switch</c> and the like); otherwise <see langword="true"/>.
    /// </returns>
    private static bool IsSimple(StatementSyntax statement) => statement is not (BlockSyntax
                                                                                or IfStatementSyntax
                                                                                or CommonForEachStatementSyntax
                                                                                or ForStatementSyntax
                                                                                or WhileStatementSyntax
                                                                                or DoStatementSyntax
                                                                                or UsingStatementSyntax
                                                                                or LockStatementSyntax
                                                                                or FixedStatementSyntax
                                                                                or TryStatementSyntax
                                                                                or SwitchStatementSyntax
                                                                                or CheckedStatementSyntax
                                                                                or UnsafeStatementSyntax
                                                                                or LabeledStatementSyntax
                                                                                or LocalFunctionStatementSyntax);

    /// <summary>
    /// Tells whether joining a body onto one line would lose a comment or directive.
    /// </summary>
    /// <param name="header">
    /// The token the body follows.
    /// </param>
    /// <param name="block">
    /// The body.
    /// </param>
    /// <param name="statement">
    /// The body's only statement.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if anything other than whitespace and line breaks sits between the header and the
    /// statement, or between the statement and the closing brace; otherwise <see langword="false"/>.
    /// </returns>
    private static bool HasComments(SyntaxToken header, BlockSyntax block, StatementSyntax statement)
    {
        var trivia = header.TrailingTrivia.Concat(block.OpenBraceToken.LeadingTrivia)
                                          .Concat(block.OpenBraceToken.TrailingTrivia)
                                          .Concat(statement.GetLeadingTrivia())
                                          .Concat(statement.GetTrailingTrivia())
                                          .Concat(block.CloseBraceToken.LeadingTrivia);

        return trivia.Any(item => !item.IsKind(SyntaxKind.WhitespaceTrivia) && !item.IsKind(SyntaxKind.EndOfLineTrivia));
    }

    #endregion Private Methods

    #region Private Fields

    private static readonly char[] LineBreaks = ['\r', '\n'];

    #endregion Private Fields
}
