using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reports LSA1502: two neighbouring fields from different groups with no blank line between them. The groups are
/// <c>const</c> fields, <c>static</c> fields (<c>static readonly</c> included) and instance fields. StyleCop already
/// orders the groups (SA1203, SA1204 and SA1214); this rule separates them.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FieldGroupSpacingAnalyzer : DiagnosticAnalyzer
{
    #region Public Properties

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptors.FieldGroupSpacing);

    #endregion Public Properties

    #region Public Methods

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeType, SyntaxKind.ClassDeclaration, SyntaxKind.StructDeclaration, SyntaxKind.RecordDeclaration, SyntaxKind.RecordStructDeclaration, SyntaxKind.InterfaceDeclaration);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reports each field that starts a new group directly below a field of another group.
    /// </summary>
    /// <param name="context">
    /// The type being analyzed.
    /// </param>
    private static void AnalyzeType(SyntaxNodeAnalysisContext context)
    {
        var members = ((TypeDeclarationSyntax)context.Node).Members;
        var text    = context.Node.SyntaxTree.GetText(context.CancellationToken);

        for (var index = 1; index < members.Count; index++)
        {
            if (members[index - 1] is not FieldDeclarationSyntax previous || members[index] is not FieldDeclarationSyntax current) { continue; }

            var previousGroup = GroupOf(previous);
            var currentGroup  = GroupOf(current);
            if (previousGroup == currentGroup) { continue; }

            // Any blank line between the two, including one above the current field's comment, separates them.
            var previousLine = text.Lines.GetLineFromPosition(previous.Span.End).LineNumber;
            var currentLine  = text.Lines.GetLineFromPosition(current.SpanStart).LineNumber;
            if (Enumerable.Range(previousLine + 1, currentLine - previousLine - 1).Any(line => IsBlank(text.Lines[line]))) { continue; }

            // The fix adds the blank line directly below the previous field, above any comment on the current one.
            var insertAt  = TextSpan.FromBounds(text.Lines[previousLine].EndIncludingLineBreak, text.Lines[previousLine].EndIncludingLineBreak);
            var newLine   = text.ToString(TextSpan.FromBounds(text.Lines[previousLine].End, text.Lines[previousLine].EndIncludingLineBreak));
            var location  = Location.Create(context.Node.SyntaxTree, current.Declaration.Variables.First().Identifier.Span);
            var arguments = new object[] { previousGroup, currentGroup };

            context.ReportDiagnostic(Diagnostic.Create(Descriptors.FieldGroupSpacing, location, FixProperties.Replace(insertAt, newLine), arguments));
        }
    }

    /// <summary>
    /// Gets the group a field belongs to.
    /// </summary>
    /// <param name="field">
    /// The field.
    /// </param>
    /// <returns>
    /// <c>const</c>, <c>static</c> or <c>instance</c>.
    /// </returns>
    private static string GroupOf(FieldDeclarationSyntax field)
    {
        if (field.Modifiers.Any(SyntaxKind.ConstKeyword)) { return "const"; }

        return field.Modifiers.Any(SyntaxKind.StaticKeyword) ? "static" : "instance";
    }

    /// <summary>
    /// Determines whether a line holds nothing but whitespace.
    /// </summary>
    /// <param name="line">
    /// The line.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the line is blank; otherwise, <see langword="false"/>.
    /// </returns>
    private static bool IsBlank(TextLine line) => string.IsNullOrWhiteSpace(line.ToString());

    #endregion Private Methods
}
