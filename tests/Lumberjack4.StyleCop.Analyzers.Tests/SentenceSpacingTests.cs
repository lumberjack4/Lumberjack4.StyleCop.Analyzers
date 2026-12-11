using System.Threading.Tasks;
using Lumberjack4.StyleCop.Analyzers.CodeFixes;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Tests LSA1601 and its fix: one space, not two or more, after the end of a sentence in comments and documentation.
/// </summary>
public sealed class SentenceSpacingTests
{
    #region Public Methods

    /// <summary>
    /// Two spaces after a full stop in a line comment are reported and become one.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task LineComment_TwoSpaces_BecomeOne() => Verify(
        """
        class C
        {
            // Ties go to the higher initiative.[|  |]The rulebook is silent on draws.
            int Value;
        }
        """,
        """
        class C
        {
            // Ties go to the higher initiative. The rulebook is silent on draws.
            int Value;
        }
        """);

    /// <summary>
    /// Question marks, exclamation marks, closing quotes and brackets, and wider gaps are all handled.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task QuestionExclamationAndClosers_AreFixed() => Verify(
        """
        class C
        {
            // Why?[|  |]Because it says "Done!"[|   |]Then it ends (see §9).[|  |]Really?![|  |]Yes...[|  |]Fine.
            int Value;
        }
        """,
        """
        class C
        {
            // Why? Because it says "Done!" Then it ends (see §9). Really?! Yes... Fine.
            int Value;
        }
        """);

    /// <summary>
    /// Documentation comments are checked, including gaps before and after tags, and block comments too.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task DocumentationAndBlockComments_AreFixed() => Verify(
        """
        class C
        {
            /// <summary>
            /// Gets the value.[|  |]<see langword="null"/> means none.
            /// Returns <see langword="null"/>.[|  |]Never throws.
            /// </summary>
            /* First.[|    |]Second. */
            int Value;
        }
        """,
        """
        class C
        {
            /// <summary>
            /// Gets the value. <see langword="null"/> means none.
            /// Returns <see langword="null"/>. Never throws.
            /// </summary>
            /* First. Second. */
            int Value;
        }
        """);

    /// <summary>
    /// Code in comments is left alone: <c>?.</c> and <c>!.</c> member access, the conditional operator, logical not,
    /// the null-forgiving operator, abbreviations, and code marked with backticks.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task CodeInComments_IsAccepted()
    {
        const string Source = """
            class C
            {
                // item?.  Name
                // value!.  Name
                // var result = ready ?  First : Second;
                // if (!  Done) { }
                // return value!  ;
                // Compare e.g.  the two markets.
                // Write `a.  B` exactly.
                int Value;
            }
            """;

        return Verify(Source, Source);
    }

    /// <summary>
    /// Code marked as code in documentation is left alone: <c>&lt;c&gt;</c> and <c>&lt;code&gt;</c> elements and
    /// attribute values.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task CodeInDocumentation_IsAccepted()
    {
        const string Source = """
            class C
            {
                /// <summary>
                /// Formats <c>"A.  B"</c> as text.
                /// </summary>
                /// <example>
                /// <code>
                /// var text = "A.  B";
                /// </code>
                /// </example>
                /// <param name="x" default="A.  B">
                /// The value.
                /// </param>
                void M(int x) { }
            }
            """;

        return Verify(Source, Source);
    }

    /// <summary>
    /// Spaces at the end of a line, and two spaces inside code itself, are not this rule's business.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task TrailingSpacesAndCode_AreAccepted()
    {
        const string Source = "class C\r\n{\r\n    // The end.  \r\n    string Text = \"A.  B\";\r\n}\r\n";

        return Verify(Source, Source);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Runs LSA1601 and its fix over a source file.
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
    private static Task Verify(string source, string fixedSource) => RuleTest.VerifyAsync<SentenceSpacingAnalyzer, ReplaceSpanCodeFixProvider>(source, fixedSource);

    #endregion Private Methods
}
