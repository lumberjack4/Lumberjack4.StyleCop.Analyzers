using Microsoft.CodeAnalysis;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Describes every rule the analyzers report: its ID, title, message, category and help link. Each analyzer reports
/// through these descriptors, and AnalyzerReleases.Unshipped.md lists the same IDs and categories (the build checks the
/// two agree).
/// </summary>
internal static class Descriptors
{
    #region Internal Fields

    /// <summary>
    /// Describes LSA1000: no whitespace after a spread element's <c>..</c>.
    /// </summary>
    internal static readonly DiagnosticDescriptor SpreadElementSpacing = Create(
        DiagnosticIds.SpreadElementSpacing,
        "Spread element must not be followed by a space",
        "Remove the space after '..'",
        "Write a spread with no space after its '..': [..cards], not [.. cards]. Visual Studio's formatter adds the space, so this removes it.");

    /// <summary>
    /// Describes LSA1001: <c>=</c> and <c>=&gt;</c> line up on consecutive lines.
    /// </summary>
    internal static readonly DiagnosticDescriptor Alignment = Create(
        DiagnosticIds.Alignment,
        "Align '=' and '=>' on consecutive lines",
        "Line this '{0}' up with the others at column {1}",
        "Line up '=' and '=>' on consecutive lines, one space after the longest left-hand side; initializer members align across blank lines.");

    /// <summary>
    /// Describes LSA1500: a single-statement body goes on its condition's line, inside braces.
    /// </summary>
    internal static readonly DiagnosticDescriptor SingleStatementBody = Create(
        DiagnosticIds.SingleStatementBody,
        "Put a single-statement body on its condition's line",
        "Put this single-statement body on its condition's line, inside braces",
        "Put a body of one simple statement on its condition's line inside braces, as in 'if (x is null) { return; }', when it fits.");

    /// <summary>
    /// Describes LSA1100: <c>#endregion</c> repeats its region's label.
    /// </summary>
    internal static readonly DiagnosticDescriptor EndRegionLabel = Create(
        DiagnosticIds.EndRegionLabel,
        "#endregion must repeat its region's label",
        "Write '#endregion {0}' to match its '#region'",
        "Every '#endregion' repeats the label of the '#region' it closes, so the end of a long region says what it ends.");

    /// <summary>
    /// Describes LSA1101: an empty property pattern says it's a null check.
    /// </summary>
    internal static readonly DiagnosticDescriptor EmptyPropertyPattern = Create(
        DiagnosticIds.EmptyPropertyPattern,
        "Empty property pattern must say it's a null check",
        "Write '{0}' instead of '{1}'",
        "A bare '{ }' pattern is easy to misread: write '{ /* not null */ } name' when it names the value, 'not null' when it doesn't, and 'null' for 'not { }'.");

    /// <summary>
    /// Describes LSA1502: a blank line separates the <c>const</c>, <c>static</c> and instance field groups.
    /// </summary>
    internal static readonly DiagnosticDescriptor FieldGroupSpacing = Create(
        DiagnosticIds.FieldGroupSpacing,
        "Separate field groups with a blank line",
        "Put a blank line between the {0} fields and the {1} fields",
        "A blank line separates the const fields from the static fields, and the static fields from the instance fields.");

    /// <summary>
    /// Describes LSA1501: a line of code is longer than <c>max_line_length</c>.
    /// </summary>
    internal static readonly DiagnosticDescriptor LineLength = Create(
        DiagnosticIds.LineLength,
        "Line is too long",
        "Line is {0} characters long; the limit is {1} (max_line_length)",
        "A line of code must fit within the .editorconfig's max_line_length (180 when it isn't set; 'off' turns the check off).");

    /// <summary>
    /// Describes LSA1600: a documentation comment line is longer than <c>lsa_doc_comment_max_line_length</c>.
    /// </summary>
    internal static readonly DiagnosticDescriptor DocCommentLineLength = Create(
        DiagnosticIds.DocCommentLineLength,
        "Documentation comment line is too long",
        "Documentation comment line is {0} characters long; the limit is {1} (lsa_doc_comment_max_line_length)",
        "A /// line must fit within lsa_doc_comment_max_line_length (120 when it isn't set; 'off' turns the check off).");

    /// <summary>
    /// Describes LSA1601: two or more spaces after the end of a sentence in a comment or documentation.
    /// </summary>
    internal static readonly DiagnosticDescriptor SentenceSpacing = Create(
        DiagnosticIds.SentenceSpacing,
        "Use one space after the end of a sentence",
        "Use one space after the end of a sentence, not {0}",
        "In comments and documentation, a sentence ending in '.', '?' or '!' is followed by one space, not two or more.");

    /// <summary>
    /// Describes LSA1602: a top-level documentation tag's content is laid out as configured.
    /// </summary>
    internal static readonly DiagnosticDescriptor DocTagLayout = Create(
        DiagnosticIds.DocTagLayout,
        "Lay out documentation tag content as configured",
        "Put the <{0}> content {1} (lsa_doc_comment_tag_layout)",
        "Top-level documentation tags follow lsa_doc_comment_tag_layout: multiline (the default) puts the content on its own lines between the tags, and inline puts it right next to them.");

    /// <summary>
    /// Describes LSA1400: the file's byte order mark doesn't match <c>charset</c>.
    /// </summary>
    internal static readonly DiagnosticDescriptor FileEncoding = Create(
        DiagnosticIds.FileEncoding,
        "File encoding doesn't match charset",
        "Save this file as {0} (charset = {1})",
        "A file's byte order mark must match charset: utf-8-bom (the default) needs one, and utf-8 must not have one.");

    /// <summary>
    /// Describes LSA1401: the file has line endings other than <c>end_of_line</c>.
    /// </summary>
    internal static readonly DiagnosticDescriptor LineEndings = Create(
        DiagnosticIds.LineEndings,
        "Line endings don't match end_of_line",
        "{0} line(s) don't end with {1} (end_of_line = {2})",
        "Every line must end with end_of_line: crlf (the default), lf or cr. It's reported once per file, on the first wrong line.");

    #endregion Internal Fields

    #region Private Methods

    /// <summary>
    /// Creates a descriptor for a warning that is on by default and links to the rule's page in the repository.
    /// </summary>
    /// <param name="id">
    /// The rule's ID, from <see cref="DiagnosticIds"/>.
    /// </param>
    /// <param name="title">
    /// The rule's short title.
    /// </param>
    /// <param name="messageFormat">
    /// The message shown for each diagnostic, with <c>{0}</c>-style placeholders for its arguments.
    /// </param>
    /// <param name="description">
    /// A longer explanation of the rule.
    /// </param>
    /// <returns>
    /// The descriptor.
    /// </returns>
    private static DiagnosticDescriptor Create(string id, string title, string messageFormat, string description)
    {
        return new DiagnosticDescriptor(id, title, messageFormat, CategoryOf(id), DiagnosticSeverity.Warning, isEnabledByDefault: true, description, $"{HelpLinkBase}{id}.md");
    }

    /// <summary>
    /// Gets a rule's category, which AnalyzerReleases.Unshipped.md must repeat.
    /// </summary>
    /// <param name="id">
    /// The rule's ID.
    /// </param>
    /// <returns>
    /// <c>Spacing</c>, <c>Layout</c> or <c>Files</c>.
    /// </returns>
    private static string CategoryOf(string id) => id.Substring(0, 5) switch
    {
        "LSA10" => "Spacing",
        "LSA11" => "Readability",
        "LSA12" => "Ordering",
        "LSA13" => "Naming",
        "LSA14" => "Maintainability",
        "LSA15" => "Layout",
        _       => "Documentation",
    };

    #endregion Private Methods

    #region Private Fields

    private const string HelpLinkBase = "https://github.com/lumberjack4/Lumberjack4.StyleCop.Analyzers/blob/main/docs/rules/";

    #endregion Private Fields
}
