using System.Threading.Tasks;
using Lumberjack4.StyleCop.Analyzers.CodeFixes;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Tests LSA1500 and its fix: a single-statement body goes on its condition's line, inside braces.
/// </summary>
public sealed class SingleStatementBodyTests
{
    #region Public Methods

    /// <summary>
    /// An <c>if</c> whose one statement sits in an Allman block is joined onto the condition's line.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task If_AllmanBody_IsJoined() => Verify(
        """
        class C
        {
            int M(int? x)
            {
                if (x is null)
                [|{|]
                    return 0;
                }

                return x.Value;
            }
        }
        """,
        """
        class C
        {
            int M(int? x)
            {
                if (x is null) { return 0; }

                return x.Value;
            }
        }
        """);

    /// <summary>
    /// Both halves of an <c>if</c>/<c>else</c> are joined, and <c>else</c> stays on its own line.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task IfElse_BothBodies_AreJoined() => Verify(
        """
        class C
        {
            void M(bool flag)
            {
                if (flag)
                [|{|]
                    M(false);
                }
                else
                [|{|]
                    M(true);
                }
            }
        }
        """,
        """
        class C
        {
            void M(bool flag)
            {
                if (flag) { M(false); }
                else { M(true); }
            }
        }
        """);

    /// <summary>
    /// A <c>foreach</c> body is joined the same way.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task ForEach_AllmanBody_IsJoined() => Verify(
        """
        class C
        {
            void M(int[] values)
            {
                foreach (var value in values)
                [|{|]
                    System.Console.WriteLine(value);
                }
            }
        }
        """,
        """
        class C
        {
            void M(int[] values)
            {
                foreach (var value in values) { System.Console.WriteLine(value); }
            }
        }
        """);

    /// <summary>
    /// A body that would pass <c>max_line_length</c> once joined keeps its Allman block.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task JoinedLineTooLong_IsIgnored()
    {
        const string Source = """
            class C
            {
                int M(int? x)
                {
                    if (x is null)
                    {
                        return 0;
                    }

                    return x.Value;
                }
            }
            """;

        return RuleTest.VerifyAsync<SingleStatementBodyAnalyzer, ReplaceSpanCodeFixProvider>(Source, Source, "max_line_length = 30");
    }

    /// <summary>
    /// A body holding a comment keeps its block, so the comment isn't lost.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task BodyWithComment_IsIgnored()
    {
        const string Source = """
            class C
            {
                int M(int? x)
                {
                    if (x is null)
                    {
                        // Nothing to count.
                        return 0;
                    }

                    return x.Value;
                }
            }
            """;

        return Verify(Source, Source);
    }

    /// <summary>
    /// A body of two statements keeps its block.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task TwoStatements_AreIgnored()
    {
        const string Source = """
            class C
            {
                void M(bool flag)
                {
                    if (flag)
                    {
                        M(false);
                        M(false);
                    }
                }
            }
            """;

        return Verify(Source, Source);
    }

    /// <summary>
    /// A body whose statement is itself an <c>if</c> keeps its block: nesting on one line is hard to read.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task NestedIf_IsIgnored()
    {
        const string Source = """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                    {
                        if (b) { M(false, false); }
                    }
                }
            }
            """;

        return Verify(Source, Source);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Runs LSA1500 and its fix over a source file.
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
    private static Task Verify(string source, string fixedSource) => RuleTest.VerifyAsync<SingleStatementBodyAnalyzer, ReplaceSpanCodeFixProvider>(source, fixedSource);

    #endregion Private Methods
}
