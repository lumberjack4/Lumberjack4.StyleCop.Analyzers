namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Holds the ID of every rule in the package, so projects can refer to them in their .editorconfig files (for example
/// <c>dotnet_diagnostic.LSA1001.severity = none</c>). IDs are numbered in StyleCop's category blocks: LSA1000s Spacing,
/// LSA1100s Readability, LSA1200s Ordering, LSA1300s Naming, LSA1400s Maintainability, LSA1500s Layout and LSA1600s
/// Documentation. An ID is permanent: other repositories depend on it, so a rule keeps its ID for life and a retired ID
/// is never reused.
/// </summary>
public static class DiagnosticIds
{
    #region Public Fields

    /// <summary>
    /// The rule that forbids whitespace after a spread element's <c>..</c>: <c>[..cards]</c>, not <c>[.. cards]</c>.
    /// </summary>
    public const string SpreadElementSpacing = "LSA1000";

    /// <summary>
    /// The rule that lines up <c>=</c> and <c>=&gt;</c> on consecutive lines.
    /// </summary>
    public const string Alignment = "LSA1001";

    /// <summary>
    /// The rule that makes <c>#endregion</c> repeat its region's label.
    /// </summary>
    public const string EndRegionLabel = "LSA1100";

    /// <summary>
    /// The rule that makes an empty property pattern say it's a null check: <c>{ /* not null */ } name</c>,
    /// <c>not null</c> or <c>null</c>.
    /// </summary>
    public const string EmptyPropertyPattern = "LSA1101";

    /// <summary>
    /// The rule that checks a file's byte order mark against <c>charset</c> (<c>utf-8-bom</c> by default).
    /// </summary>
    public const string FileEncoding = "LSA1400";

    /// <summary>
    /// The rule that checks a file's line endings against <c>end_of_line</c> (<c>crlf</c> by default).
    /// </summary>
    public const string LineEndings = "LSA1401";

    /// <summary>
    /// The rule that puts a single-statement body on the same line as its condition, inside braces.
    /// </summary>
    public const string SingleStatementBody = "LSA1500";

    /// <summary>
    /// The rule that limits the length of a line of code (<c>max_line_length</c>, 180 by default).
    /// </summary>
    public const string LineLength = "LSA1501";

    /// <summary>
    /// The rule that puts a blank line between the <c>const</c>, <c>static</c> and instance field groups.
    /// </summary>
    public const string FieldGroupSpacing = "LSA1502";

    /// <summary>
    /// The rule that limits the length of a documentation comment line (<c>lsa_doc_comment_max_line_length</c>, 120 by
    /// default).
    /// </summary>
    public const string DocCommentLineLength = "LSA1600";

    /// <summary>
    /// The rule that allows one space, not two or more, after the end of a sentence in a comment or documentation.
    /// </summary>
    public const string SentenceSpacing = "LSA1601";

    /// <summary>
    /// The rule that lays out a top-level documentation tag's content as configured
    /// (<c>lsa_doc_comment_tag_layout</c>, <c>multiline</c> by default).
    /// </summary>
    public const string DocTagLayout = "LSA1602";

    #endregion Public Fields
}
