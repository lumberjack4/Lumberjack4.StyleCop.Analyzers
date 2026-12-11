using System.Threading.Tasks;
using Lumberjack4.StyleCop.Analyzers.CodeFixes;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Tests LSA1000 and its fix: no whitespace after a spread element's <c>..</c>.
/// </summary>
public sealed class SpreadElementSpacingTests
{
    #region Public Methods

    /// <summary>
    /// A space after <c>..</c> is reported and removed.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task SpaceAfterDots_IsRemoved() => Verify(
        """
        using System.Collections.Generic;

        class C
        {
            List<int> M(List<int> first) => [..[| |]first];
        }
        """,
        """
        using System.Collections.Generic;

        class C
        {
            List<int> M(List<int> first) => [..first];
        }
        """);

    /// <summary>
    /// Several spaces, on a spread that isn't the first element, are all removed.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task SpacesAfterLaterSpread_AreRemoved() => Verify(
        """
        using System.Collections.Generic;

        class C
        {
            List<int> M(List<int> rest) => [1, 2, ..[|   |]rest];
        }
        """,
        """
        using System.Collections.Generic;

        class C
        {
            List<int> M(List<int> rest) => [1, 2, ..rest];
        }
        """);

    /// <summary>
    /// A spread with no space is accepted.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task NoSpace_IsAccepted()
    {
        const string Source = """
            using System.Collections.Generic;

            class C
            {
                List<int> M(List<int> first) => [..first];
            }
            """;

        return Verify(Source, Source);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Runs LSA1000 and its fix over a source file.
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
    private static Task Verify(string source, string fixedSource) => RuleTest.VerifyAsync<SpreadElementSpacingAnalyzer, ReplaceSpanCodeFixProvider>(source, fixedSource);

    #endregion Private Methods
}
