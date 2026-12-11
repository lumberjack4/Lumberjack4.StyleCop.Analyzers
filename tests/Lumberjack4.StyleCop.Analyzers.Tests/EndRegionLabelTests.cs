using System.Threading.Tasks;
using Lumberjack4.StyleCop.Analyzers.CodeFixes;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Tests LSA1100 and its fix: <c>#endregion</c> repeats its region's label.
/// </summary>
public sealed class EndRegionLabelTests
{
    #region Public Methods

    /// <summary>
    /// A bare <c>#endregion</c> gets its region's label.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task MissingLabel_IsAdded() => Verify(
        """
        class C
        {
            #region Public Methods

            public void M() { }

            [|#endregion|]
        }
        """,
        """
        class C
        {
            #region Public Methods

            public void M() { }

            #endregion Public Methods
        }
        """);

    /// <summary>
    /// A wrong label is replaced, so an <c>#endregion</c> never claims to close a different region.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task WrongLabel_IsReplaced() => Verify(
        """
        class C
        {
            #region Private Fields

            private int _count;

            [|#endregion Public Fields|]
        }
        """,
        """
        class C
        {
            #region Private Fields

            private int _count;

            #endregion Private Fields
        }
        """);

    /// <summary>
    /// A matching label, and a region with no label at all, are both accepted.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task MatchingOrUnlabelled_IsAccepted()
    {
        const string Source = """
            class C
            {
                #region Public Methods

                public void M() { }

                #endregion Public Methods

                #region

                private int _count;

                #endregion
            }
            """;

        return Verify(Source, Source);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Runs LSA1100 and its fix over a source file.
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
    private static Task Verify(string source, string fixedSource) => RuleTest.VerifyAsync<EndRegionLabelAnalyzer, ReplaceSpanCodeFixProvider>(source, fixedSource);

    #endregion Private Methods
}
