using System.Threading.Tasks;
using Lumberjack4.StyleCop.Analyzers.CodeFixes;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Tests LSA1101 and its fix: an empty property pattern says it's a null check.
/// </summary>
public sealed class EmptyPropertyPatternTests
{
    #region Public Methods

    /// <summary>
    /// A named empty pattern is reported, and the fix adds the comment inside the braces.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task NamedPattern_GetsComment() => Verify(
        """
        class C
        {
            int M(object? value) => value is [|{ }|] text ? 1 : 0;
        }
        """,
        """
        class C
        {
            int M(object? value) => value is { /* not null */ } text ? 1 : 0;
        }
        """);
    /// <summary>
    /// Braces with no space between them are reported and fixed the same way.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task NamedPatternWithoutSpace_GetsComment() => Verify(
        """
        class C
        {
            int M(object? value) => value is [|{}|] text ? 1 : 0;
        }
        """,
        """
        class C
        {
            int M(object? value) => value is { /* not null */ } text ? 1 : 0;
        }
        """);
    /// <summary>
    /// An unnamed empty pattern becomes <c>not null</c>.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task UnnamedPattern_BecomesNotNull() => Verify(
        """
        class C
        {
            bool M(object? value) => value is [|{ }|];
        }
        """,
        """
        class C
        {
            bool M(object? value) => value is not null;
        }
        """);
    /// <summary>
    /// A pattern named with a discard names nothing, so it becomes <c>not null</c>.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task DiscardPattern_BecomesNotNull() => Verify(
        """
        class C
        {
            bool M(object? value) => value is [|{ } _|];
        }
        """,
        """
        class C
        {
            bool M(object? value) => value is not null;
        }
        """);
    /// <summary>
    /// <c>not { }</c> is a null check, so it becomes <c>null</c>.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task NotEmptyPattern_BecomesNull() => Verify(
        """
        class C
        {
            bool M(object? value) => value is [|not { }|];
        }
        """,
        """
        class C
        {
            bool M(object? value) => value is null;
        }
        """);
    /// <summary>
    /// An empty pattern nested in a property pattern or a switch arm is reported too.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task NestedAndSwitchPatterns_AreReported() => Verify(
        """
        class C
        {
            string? Name { get; }

            int M(C? value) => value switch
            {
                { Name: [|{ }|] } => 1,
                [|{ }|]           => 2,
                _                 => 3,
            };
        }
        """,
        """
        class C
        {
            string? Name { get; }

            int M(C? value) => value switch
            {
                { Name: not null } => 1,
                not null           => 2,
                _                 => 3,
            };
        }
        """);
    /// <summary>
    /// A commented pattern, and patterns that name a type or a property, are accepted.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task CommentedAndNonEmptyPatterns_AreAccepted()
    {
        const string Source = """
            class C
            {
                string? Name { get; }

                int M(object? value)
                {
                    if (value is { /* not null */ } named) { return 1; }

                    if (value is string { } text) { return text.Length; }

                    return value is C { Name: "x" } ? 2 : 0;
                }
            }
            """;

        return Verify(Source, Source);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Runs LSA1101 and its fix over a source file.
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
    private static Task Verify(string source, string fixedSource) => RuleTest.VerifyAsync<EmptyPropertyPatternAnalyzer, ReplaceSpanCodeFixProvider>(source, fixedSource);

    #endregion Private Methods
}
