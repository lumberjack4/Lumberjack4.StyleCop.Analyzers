using System.Threading.Tasks;
using Lumberjack4.StyleCop.Analyzers.CodeFixes;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Tests LSA1602 and its fix: a top-level documentation tag's content is laid out as configured.
/// </summary>
public sealed class DocTagLayoutTests
{
    #region Public Methods

    /// <summary>
    /// In the default multiline layout, a one-line tag is split onto three lines.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task OneLineTag_IsSplit() => Verify(
        """
        class C
        {
            /// <summary>
            /// Gets the name.
            /// </summary>
            /// [|<param name="value">|]The value.</param>
            void M(int value) { }
        }
        """,
        """
        class C
        {
            /// <summary>
            /// Gets the name.
            /// </summary>
            /// <param name="value">
            /// The value.
            /// </param>
            void M(int value) { }
        }
        """);

    /// <summary>
    /// Content that starts on the tag's line and wraps keeps its own line breaks when it is moved.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task WrappedContent_IsMovedBetweenTags() => Verify(
        """
        class C
        {
            /// [|<summary>|]Gets the first part
            /// and the second part.</summary>
            void M() { }
        }
        """,
        """
        class C
        {
            /// <summary>
            /// Gets the first part
            /// and the second part.
            /// </summary>
            void M() { }
        }
        """);

    /// <summary>
    /// A tag whose closing tag shares the content's last line is reported too.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task ClosingTagOnContentLine_IsSplit() => Verify(
        """
        class C
        {
            /// [|<returns>|]
            /// The count.</returns>
            int M() => 0;
        }
        """,
        """
        class C
        {
            /// <returns>
            /// The count.
            /// </returns>
            int M() => 0;
        }
        """);

    /// <summary>
    /// Multiline tags, empty tags, <c>inheritdoc</c>, inline tags such as <c>see</c>, and unknown tags are accepted.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task MultilineAndUncheckedTags_AreAccepted()
    {
        const string Source = """
            interface I
            {
                /// <summary>
                /// Gets the <see cref="I"/> value, as <c>int</c>.
                /// </summary>
                /// <note>Not a standard tag.</note>
                /// <returns></returns>
                int M();
            }

            class C : I
            {
                /// <inheritdoc/>
                public int M() => 0;
            }
            """;

        return Verify(Source, Source);
    }

    /// <summary>
    /// In the inline layout, a multiline tag is joined onto the tag's line.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task InlineLayout_JoinsContent() => Verify(
        """
        class C
        {
            /// [|<summary>|]
            /// Gets the name.
            /// </summary>
            void M() { }
        }
        """,
        """
        class C
        {
            /// <summary>Gets the name.</summary>
            void M() { }
        }
        """,
        "lsa_doc_comment_tag_layout = inline");

    /// <summary>
    /// In the inline layout, content wrapped across lines keeps its breaks and only the ends move.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task InlineLayout_KeepsWrapping() => Verify(
        """
        class C
        {
            /// [|<returns>|]
            /// The first part
            /// and the second part.
            /// </returns>
            int M() => 0;
        }
        """,
        """
        class C
        {
            /// <returns>The first part
            /// and the second part.</returns>
            int M() => 0;
        }
        """,
        "lsa_doc_comment_tag_layout = inline");

    /// <summary>
    /// The inline tag list overrides the multiline layout for the tags it names.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task InlineTagList_OverridesLayout() => Verify(
        """
        class C
        {
            /// [|<summary>|]Gets the name.</summary>
            /// <param name="value">The value.</param>
            /// [|<returns>|]
            /// The count.
            /// </returns>
            int M(int value) => value;
        }
        """,
        """
        class C
        {
            /// <summary>
            /// Gets the name.
            /// </summary>
            /// <param name="value">The value.</param>
            /// <returns>The count.</returns>
            int M(int value) => value;
        }
        """,
        "lsa_doc_comment_inline_tags = param, returns");

    /// <summary>
    /// The multiline tag list overrides the inline layout for the tags it names.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task MultilineTagList_OverridesLayout() => Verify(
        """
        class C
        {
            /// [|<summary>|]Gets the name.</summary>
            /// [|<param name="value">|]
            /// The value.
            /// </param>
            void M(int value) { }
        }
        """,
        """
        class C
        {
            /// <summary>
            /// Gets the name.
            /// </summary>
            /// <param name="value">The value.</param>
            void M(int value) { }
        }
        """,
        "lsa_doc_comment_tag_layout = inline\r\nlsa_doc_comment_multiline_tags = summary");

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Runs LSA1602 and its fix over a source file.
    /// </summary>
    /// <param name="source">
    /// The source, with expected diagnostics marked.
    /// </param>
    /// <param name="fixedSource">
    /// The source once fixed.
    /// </param>
    /// <param name="editorConfig">
    /// Lines for the <c>[*.cs]</c> section of an .editorconfig, or <see langword="null"/> for none.
    /// </param>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    private static Task Verify(string source, string fixedSource, string? editorConfig = null) => RuleTest.VerifyAsync<DocTagLayoutAnalyzer, ReplaceSpanCodeFixProvider>(source, fixedSource, editorConfig);

    #endregion Private Methods
}
