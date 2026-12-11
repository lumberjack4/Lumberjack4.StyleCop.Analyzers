using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reports LSA1001: an <c>=</c> or <c>=&gt;</c> that doesn't line up with its neighbours. Visual Studio's formatter and
/// <c>dotnet format whitespace</c> both collapse alignment to a single space, so this rule and its fix restore it. The
/// groups are runs of single-variable assignments, declarations and field initializers on consecutive lines, and the
/// members of one object initializer or switch expression (across blank lines and comments). In each group the final
/// <c>=</c> or <c>&gt;</c> of every operator lines up, so <c>x += 1;</c> sits under <c>y  = 2;</c>, as close to the
/// longest left-hand side as it can. docs/rules/LSA1001.md has the details and the exceptions.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AlignmentAnalyzer : DiagnosticAnalyzer
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptors.Alignment);

    #endregion Public Properties

    #region Public Methods

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInitializer, SyntaxKind.ObjectInitializerExpression, SyntaxKind.WithInitializerExpression);
        context.RegisterSyntaxNodeAction(AnalyzeAnonymousObject, SyntaxKind.AnonymousObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeSwitchExpression, SyntaxKind.SwitchExpression);
        context.RegisterSyntaxNodeAction(AnalyzeStatements, SyntaxKind.Block, SyntaxKind.SwitchSection);
        context.RegisterSyntaxNodeAction(AnalyzeFields, SyntaxKind.ClassDeclaration, SyntaxKind.StructDeclaration, SyntaxKind.RecordDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeFields, SyntaxKind.RecordStructDeclaration);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Lines up the <c>=</c> of an object initializer's or <c>with</c> expression's members.
    /// </summary>
    /// <param name="context">
    /// The initializer being analyzed.
    /// </param>
    private static void AnalyzeInitializer(SyntaxNodeAnalysisContext context)
    {
        // Only `Name = value` and `[key] = value` members have an `=`; the group runs across blank lines and comments.
        var text  = context.Node.SyntaxTree.GetText(context.CancellationToken);
        var items = new List<(int LeftEnd, SyntaxToken Operator)>();
        foreach (var expression in ((InitializerExpressionSyntax)context.Node).Expressions)
        {
            if (expression is AssignmentExpressionSyntax assignment && StartsLine(text, assignment)) { AddItem(text, items, assignment.Left.Span.End, assignment.OperatorToken); }
        }

        ReportGroup(context, text, items);
    }

    /// <summary>
    /// Lines up the <c>=</c> of an anonymous object's named members.
    /// </summary>
    /// <param name="context">
    /// The anonymous object creation being analyzed.
    /// </param>
    private static void AnalyzeAnonymousObject(SyntaxNodeAnalysisContext context)
    {
        // Members written `name = value` take part; members that borrow their name (`new { status }`) have no `=`.
        var text  = context.Node.SyntaxTree.GetText(context.CancellationToken);
        var items = new List<(int LeftEnd, SyntaxToken Operator)>();
        foreach (var member in ((AnonymousObjectCreationExpressionSyntax)context.Node).Initializers)
        {
            if (member.NameEquals is not null && StartsLine(text, member)) { AddItem(text, items, member.NameEquals.Name.Span.End, member.NameEquals.EqualsToken); }
        }

        ReportGroup(context, text, items);
    }

    /// <summary>
    /// Lines up the <c>=&gt;</c> of a switch expression's arms.
    /// </summary>
    /// <param name="context">
    /// The switch expression being analyzed.
    /// </param>
    private static void AnalyzeSwitchExpression(SyntaxNodeAnalysisContext context)
    {
        // An arm's left-hand side is its pattern, plus its `when` clause if it has one.
        var text  = context.Node.SyntaxTree.GetText(context.CancellationToken);
        var items = new List<(int LeftEnd, SyntaxToken Operator)>();
        foreach (var arm in ((SwitchExpressionSyntax)context.Node).Arms)
        {
            var leftEnd = arm.WhenClause is null ? arm.Pattern.Span.End : arm.WhenClause.Span.End;
            if (StartsLine(text, arm)) { AddItem(text, items, leftEnd, arm.EqualsGreaterThanToken); }
        }

        ReportGroup(context, text, items);
    }

    /// <summary>
    /// Lines up the <c>=</c> of assignments and declarations on consecutive lines in a block or switch section.
    /// </summary>
    /// <param name="context">
    /// The block or switch section being analyzed.
    /// </param>
    private static void AnalyzeStatements(SyntaxNodeAnalysisContext context)
    {
        // Each statement either takes part (one variable, one `=`) or, by being left out, ends the run before it.
        var text       = context.Node.SyntaxTree.GetText(context.CancellationToken);
        var statements = context.Node is BlockSyntax block ? block.Statements : ((SwitchSectionSyntax)context.Node).Statements;
        var candidates = statements.Select(statement => statement switch
        {
            LocalDeclarationStatementSyntax local                                           => FromDeclaration(text, local.Declaration),
            ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment } => FromAssignment(text, assignment),
            _                                                                               => null,
        });

        ReportRuns(context, text, candidates);
    }

    /// <summary>
    /// Lines up the <c>=</c> of field initializers on consecutive lines in a type.
    /// </summary>
    /// <param name="context">
    /// The type being analyzed.
    /// </param>
    private static void AnalyzeFields(SyntaxNodeAnalysisContext context)
    {
        // Documented fields are never on consecutive lines, so in practice this lines up private fields and constants.
        var text       = context.Node.SyntaxTree.GetText(context.CancellationToken);
        var candidates = ((TypeDeclarationSyntax)context.Node).Members.Select(member => member is FieldDeclarationSyntax field ? FromDeclaration(text, field.Declaration) : null);

        ReportRuns(context, text, candidates);
    }

    /// <summary>
    /// Splits a sequence of candidates into runs on consecutive lines and checks each run.
    /// </summary>
    /// <param name="context">
    /// The node being analyzed.
    /// </param>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="candidates">
    /// One entry per statement or member, in order: its left-hand side's end and operator, or <see langword="null"/>
    /// when it doesn't take part.
    /// </param>
    private static void ReportRuns(SyntaxNodeAnalysisContext context, SourceText text, IEnumerable<(int LeftEnd, SyntaxToken Operator)?> candidates)
    {
        var run          = new List<(int LeftEnd, SyntaxToken Operator)>();
        var previousLine = -2;
        foreach (var candidate in candidates)
        {
            // A run ends at anything that isn't the very next line: a blank line, a comment, a longer statement, or a
            // statement that doesn't take part at all.
            var line = candidate is null ? -2 : text.Lines.GetLineFromPosition(candidate.Value.Operator.SpanStart).LineNumber;
            if (candidate is null || line != previousLine + 1)
            {
                ReportGroup(context, text, run);
                run.Clear();
            }

            if (candidate is not null) { run.Add(candidate.Value); }

            previousLine = line;
        }

        ReportGroup(context, text, run);
    }

    /// <summary>
    /// Reports every operator in a group that isn't one space after the group's longest left-hand side.
    /// </summary>
    /// <param name="context">
    /// The node being analyzed.
    /// </param>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="items">
    /// The group's members: each left-hand side's end and its operator.
    /// </param>
    private static void ReportGroup(SyntaxNodeAnalysisContext context, SourceText text, List<(int LeftEnd, SyntaxToken Operator)> items)
    {
        // A group of one has nothing to line up with.
        if (items.Count < 2) { return; }

        // The operators' last characters line up (the `=` of `+=` under a plain `=`), as close as the longest left-hand
        // side allows: at least one space before every operator, so extra padding is removed as well as added.
        var targetEnd = items.Max(item => Column(text, item.LeftEnd) + 1 + item.Operator.Span.Length);
        foreach (var (leftEnd, token) in items)
        {
            var targetStart = targetEnd - token.Span.Length;
            if (Column(text, token.SpanStart) == targetStart) { continue; }

            var gap         = TextSpan.FromBounds(leftEnd, token.SpanStart);
            var replacement = new string(' ', targetStart - Column(text, leftEnd));
            var column      = (targetStart + 1).ToString(CultureInfo.InvariantCulture);
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.Alignment, token.GetLocation(), FixProperties.Replace(gap, replacement), token.Text, column));
        }
    }

    /// <summary>
    /// Adds a member to a group if its operator can be moved.
    /// </summary>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="items">
    /// The group.
    /// </param>
    /// <param name="leftEnd">
    /// The end of the member's left-hand side.
    /// </param>
    /// <param name="token">
    /// The member's operator.
    /// </param>
    private static void AddItem(SourceText text, List<(int LeftEnd, SyntaxToken Operator)> items, int leftEnd, SyntaxToken token)
    {
        var candidate = Candidate(text, leftEnd, token);
        if (candidate is not null) { items.Add(candidate.Value); }
    }

    /// <summary>
    /// Pairs a declaration's variable with its <c>=</c>, if it declares exactly one variable with an initializer.
    /// </summary>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="declaration">
    /// The declaration.
    /// </param>
    /// <returns>
    /// The pair, or <see langword="null"/> when the declaration doesn't take part.
    /// </returns>
    private static (int LeftEnd, SyntaxToken Operator)? FromDeclaration(SourceText text, VariableDeclarationSyntax declaration)
    {
        // `int a = 1, b = 2;` has two `=` on one line, which can't line up with anything; leave it out.
        if (declaration.Variables.Count != 1 || declaration.Variables[0].Initializer is not { } initializer) { return null; }

        return Candidate(text, declaration.Variables[0].Identifier.Span.End, initializer.EqualsToken);
    }

    /// <summary>
    /// Pairs an assignment's target with its operator, unless the assignment deconstructs.
    /// </summary>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="assignment">
    /// The assignment.
    /// </param>
    /// <returns>
    /// The pair, or <see langword="null"/> for a deconstruction such as <c>(a, b) = (b, a);</c> or
    /// <c>var (x, y) = point;</c>, which reads as a single unit rather than one of a column of assignments.
    /// </returns>
    private static (int LeftEnd, SyntaxToken Operator)? FromAssignment(SourceText text, AssignmentExpressionSyntax assignment)
    {
        if (assignment.Left is TupleExpressionSyntax or DeclarationExpressionSyntax) { return null; }

        return Candidate(text, assignment.Left.Span.End, assignment.OperatorToken);
    }

    /// <summary>
    /// Pairs a left-hand side with its operator, if only spaces separate them.
    /// </summary>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="leftEnd">
    /// The end of the left-hand side.
    /// </param>
    /// <param name="token">
    /// The operator.
    /// </param>
    /// <returns>
    /// The pair, or <see langword="null"/> when a line break or comment sits between them: moving the operator would
    /// change more than spacing.
    /// </returns>
    private static (int LeftEnd, SyntaxToken Operator)? Candidate(SourceText text, int leftEnd, SyntaxToken token)
    {
        if (token.IsMissing || token.SpanStart < leftEnd) { return null; }

        for (var position = leftEnd; position < token.SpanStart; position++)
        {
            if (text[position] != ' ' && text[position] != '\t') { return null; }
        }

        return (leftEnd, token);
    }

    /// <summary>
    /// Tells whether a node is the first thing on its line.
    /// </summary>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="node">
    /// The node.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if only whitespace comes before the node on its line; otherwise <see langword="false"/>.
    /// </returns>
    private static bool StartsLine(SourceText text, SyntaxNode node)
    {
        var start = text.Lines.GetLineFromPosition(node.SpanStart).Start;
        for (var position = start; position < node.SpanStart; position++)
        {
            if (!char.IsWhiteSpace(text[position])) { return false; }
        }

        return true;
    }

    /// <summary>
    /// Gets the zero-based column of a position.
    /// </summary>
    /// <param name="text">
    /// The file's text.
    /// </param>
    /// <param name="position">
    /// The position.
    /// </param>
    /// <returns>
    /// The number of characters between the start of the position's line and the position.
    /// </returns>
    private static int Column(SourceText text, int position) => position - text.Lines.GetLineFromPosition(position).Start;

    #endregion Private Methods
}
