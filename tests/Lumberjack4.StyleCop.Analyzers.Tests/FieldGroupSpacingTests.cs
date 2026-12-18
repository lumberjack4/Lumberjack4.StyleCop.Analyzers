using System.Threading.Tasks;
using Lumberjack4.StyleCop.Analyzers.CodeFixes;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Tests LSA1502 and its fix: a blank line separates the <c>const</c>, <c>static</c> and instance field groups.
/// </summary>
public sealed class FieldGroupSpacingTests
{
    #region Public Methods

    /// <summary>
    /// A blank line is added between the <c>const</c> and <c>static</c> fields, and the <c>static</c> and instance fields.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task TouchingGroups_GetBlankLines() => Verify(
        """
        class C
        {
            private const int Max = 4;
            private static readonly int [|Shared|] = 1;
            private static int counter;
            private readonly int [|first|];
            private int second;
        }
        """,
        """
        class C
        {
            private const int Max = 4;

            private static readonly int Shared = 1;
            private static int counter;

            private readonly int first;
            private int second;
        }
        """);
    /// <summary>
    /// The blank line goes above a comment on the field that starts the new group.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task CommentedField_GetsBlankLineAboveComment() => Verify(
        """
        class C
        {
            private const int Max = 4;
            // Shared by every instance.
            private static int [|counter|];
        }
        """,
        """
        class C
        {
            private const int Max = 4;

            // Shared by every instance.
            private static int counter;
        }
        """);
    /// <summary>
    /// Groups already separated by a blank line, fields of one group, and fields split by another member are accepted.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task SeparatedGroups_AreAccepted()
    {
        const string Source = """
            class C
            {
                private const int Max = 4;

                // Shared by every instance.
                private static int counter;

                private readonly int first;
                private int second;

                int M() => first + second + counter + Max;
                private int third;
            }
            """;

        return Verify(Source, Source);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Runs LSA1502 and its fix over a source file.
    /// </summary>
    /// <param name="source">
    /// The source, with expected diagnostics marked.
    /// </param>
    /// <param name="fixedSource">
    /// The source once fixed.
    /// </param>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    private static Task Verify(string source, string fixedSource) => RuleTest.VerifyAsync<FieldGroupSpacingAnalyzer, ReplaceSpanCodeFixProvider>(source, fixedSource);

    #endregion Private Methods
}
