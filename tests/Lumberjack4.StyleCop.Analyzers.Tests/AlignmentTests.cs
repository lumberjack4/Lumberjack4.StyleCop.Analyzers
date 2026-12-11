using System.Threading.Tasks;
using Lumberjack4.StyleCop.Analyzers.CodeFixes;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Tests LSA1001 and its fix: <c>=</c> and <c>=&gt;</c> line up on consecutive lines.
/// </summary>
public sealed class AlignmentTests
{
    #region Public Methods

    /// <summary>
    /// An object initializer member that is one space short is padded to line up with the longest name.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task ObjectInitializer_ShortMember_IsPadded() => Verify(
        $$"""
        {{Options}}
        class C
        {
            Options M() => new Options
            {
                Period = 1,
                Phase [|=|] 2,
                Seed   = 3,
            };
        }
        """,
        $$"""
        {{Options}}
        class C
        {
            Options M() => new Options
            {
                Period = 1,
                Phase  = 2,
                Seed   = 3,
            };
        }
        """);

    /// <summary>
    /// Extra padding is removed, so the operators sit one space after the longest name.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task ObjectInitializer_ExtraPadding_IsRemoved() => Verify(
        $$"""
        {{Options}}
        class C
        {
            Options M() => new Options
            {
                Period    [|=|] 1,
                Phase     [|=|] 2,
            };
        }
        """,
        $$"""
        {{Options}}
        class C
        {
            Options M() => new Options
            {
                Period = 1,
                Phase  = 2,
            };
        }
        """);

    /// <summary>
    /// An object initializer's members line up across blank lines and comments (the house style's rule).
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task ObjectInitializer_AcrossBlankLinesAndComments_IsAligned() => Verify(
        $$"""
        {{Options}}
        class C
        {
            Options M() => new Options
            {
                Period = 1,

                // The seed decides every shuffle.
                Seed [|=|] 3,
            };
        }
        """,
        $$"""
        {{Options}}
        class C
        {
            Options M() => new Options
            {
                Period = 1,

                // The seed decides every shuffle.
                Seed   = 3,
            };
        }
        """);

    /// <summary>
    /// An initializer written on one line has nothing to line up.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task ObjectInitializer_OnOneLine_IsIgnored()
    {
        const string Source = Options + """
            class C
            {
                Options M() => new Options { Period = 1, Phase = 2 };
            }
            """;

        return Verify(Source, Source);
    }

    /// <summary>
    /// Declarations and assignments on consecutive lines line up, with the <c>=</c> of a compound operator under the
    /// plain ones.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task Statements_OnConsecutiveLines_AreAligned() => Verify(
        """
        class C
        {
            int M()
            {
                var left [|=|] 1;
                var right = 2;
                left [|+=|] right;

                return left;
            }
        }
        """,
        """
        class C
        {
            int M()
            {
                var left  = 1;
                var right = 2;
                left     += right;

                return left;
            }
        }
        """);

    /// <summary>
    /// A deconstruction takes no part, so the statements either side of it aren't lined up with it.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task Deconstruction_IsIgnored()
    {
        const string Source = """
            class C
            {
                void M(int[] list, int i)
                {
                    var j = i - 1;
                    (list[i], list[j]) = (list[j], list[i]);
                    var (low, high) = (list[0], list[1]);
                }
            }
            """;

        return Verify(Source, Source);
    }

    /// <summary>
    /// A blank line ends a run of statements, so statements either side of it don't line up.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task Statements_SeparatedByBlankLine_AreIgnored()
    {
        const string Source = """
            class C
            {
                int M()
                {
                    var a = 1;

                    var longer = 2;

                    return a + longer;
                }
            }
            """;

        return Verify(Source, Source);
    }

    /// <summary>
    /// A statement that isn't an assignment ends the run.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task Statements_SeparatedByOtherStatement_AreIgnored()
    {
        const string Source = """
            class C
            {
                void M()
                {
                    var a = 1;
                    System.Console.WriteLine(a);
                    var longer = 2;
                    System.Console.WriteLine(longer);
                }
            }
            """;

        return Verify(Source, Source);
    }

    /// <summary>
    /// A switch expression's arms line up their <c>=&gt;</c>.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task SwitchExpressionArms_AreAligned() => Verify(
        """
        class C
        {
            int M(int zone) => zone switch
            {
                1 [|=>|] 2,
                10 => 1,
                _ [|=>|] 0,
            };
        }
        """,
        """
        class C
        {
            int M(int zone) => zone switch
            {
                1  => 2,
                10 => 1,
                _  => 0,
            };
        }
        """);

    /// <summary>
    /// Field initializers on consecutive lines line up.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task Fields_OnConsecutiveLines_AreAligned() => Verify(
        """
        class C
        {
            private const int Low [|=|] 1;
            private const int Highest = 9;
        }
        """,
        """
        class C
        {
            private const int Low     = 1;
            private const int Highest = 9;
        }
        """);

    /// <summary>
    /// An operator on a different line from its left-hand side isn't moved.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task OperatorOnNextLine_IsIgnored()
    {
        const string Source = """
            class C
            {
                int M()
                {
                    var a
                        = 1;
                    var longer = 2;

                    return a + longer;
                }
            }
            """;

        return Verify(Source, Source);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Runs LSA1001 and its fix over a source file.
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
    private static Task Verify(string source, string fixedSource) => RuleTest.VerifyAsync<AlignmentAnalyzer, ReplaceSpanCodeFixProvider>(source, fixedSource);

    #endregion Private Methods

    #region Private Fields

    private const string Options = """
        class Options
        {
            public int Period { get; set; }
            public int Phase { get; set; }
            public int Seed { get; set; }
        }

        """;

    #endregion Private Fields
}
