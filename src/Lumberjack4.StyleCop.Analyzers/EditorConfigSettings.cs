using System;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reads the .editorconfig settings the rules depend on, so each project can choose its own limits. The standard keys
/// (<c>max_line_length</c>, <c>charset</c>, <c>end_of_line</c>) are used where one exists; the package's own keys start
/// with <c>lsa_</c>. When a key isn't set, the rules fall back to the house style's values. It also reads the one MSBuild
/// property the package makes visible to analyzers.
/// </summary>
internal static class EditorConfigSettings
{
    #region Internal Fields

    /// <summary>
    /// The standard key for the longest allowed line of code.
    /// </summary>
    internal const string MaxLineLength = "max_line_length";

    /// <summary>
    /// The package's key for the longest allowed documentation comment line.
    /// </summary>
    internal const string DocCommentMaxLineLength = "lsa_doc_comment_max_line_length";

    /// <summary>
    /// The package's key for the layout of the standard top-level documentation tags (<c>multiline</c> or
    /// <c>inline</c>).
    /// </summary>
    internal const string DocTagLayout = "lsa_doc_comment_tag_layout";

    /// <summary>
    /// The package's key for the documentation tags that always use the <c>multiline</c> layout, whatever
    /// <see cref="DocTagLayout"/> says.
    /// </summary>
    internal const string DocTagMultilineTags = "lsa_doc_comment_multiline_tags";

    /// <summary>
    /// The package's key for the documentation tags that always use the <c>inline</c> layout, whatever
    /// <see cref="DocTagLayout"/> says.
    /// </summary>
    internal const string DocTagInlineTags = "lsa_doc_comment_inline_tags";

    /// <summary>
    /// The standard key for a file's character set (<c>utf-8</c> or <c>utf-8-bom</c>).
    /// </summary>
    internal const string Charset = "charset";

    /// <summary>
    /// The standard key for a file's line endings (<c>crlf</c>, <c>lf</c> or <c>cr</c>).
    /// </summary>
    internal const string EndOfLine = "end_of_line";

    /// <summary>
    /// The key for the MSBuild property <c>BuildingInsideVisualStudio</c>, which is <c>true</c> in every build Visual
    /// Studio runs, including the background builds behind its live analysis. The package's
    /// <c>build/Lumberjack4.StyleCop.Analyzers.props</c> makes it visible to analyzers.
    /// </summary>
    internal const string BuildingInsideVisualStudio = "build_property.BuildingInsideVisualStudio";

    /// <summary>
    /// The house style's longest line of code, used when <see cref="MaxLineLength"/> isn't set.
    /// </summary>
    internal const int DefaultMaxLineLength = 180;

    /// <summary>
    /// The house style's longest documentation comment line, used when <see cref="DocCommentMaxLineLength"/> isn't set.
    /// </summary>
    internal const int DefaultDocCommentMaxLineLength = 120;

    /// <summary>
    /// The house style's character set, used when <see cref="Charset"/> isn't set.
    /// </summary>
    internal const string DefaultCharset = "utf-8-bom";

    /// <summary>
    /// The house style's line endings, used when <see cref="EndOfLine"/> isn't set.
    /// </summary>
    internal const string DefaultEndOfLine = "crlf";

    #endregion Internal Fields

    #region Internal Methods

    /// <summary>
    /// Gets a line-length limit for a file.
    /// </summary>
    /// <param name="options">
    /// The analyzer options, which carry the .editorconfig settings.
    /// </param>
    /// <param name="tree">
    /// The file.
    /// </param>
    /// <param name="key">
    /// The setting's key.
    /// </param>
    /// <param name="defaultValue">
    /// The limit when the key isn't set or isn't a positive number.
    /// </param>
    /// <returns>
    /// The limit, or <see cref="Int32.MaxValue"/> when the setting is <c>off</c>.
    /// </returns>
    internal static int GetLimit(AnalyzerOptions options, SyntaxTree tree, string key, int defaultValue)
    {
        // "off" is the value .editorconfig uses to switch max_line_length off; honour it for every limit.
        var value = GetValue(options, tree, key);
        if (value is null) { return defaultValue; }

        if (String.Equals(value, "off", StringComparison.OrdinalIgnoreCase)) { return Int32.MaxValue; }

        // Anything that isn't a positive whole number is a typo: fall back to the default rather than check nothing.
        return Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var limit) && limit > 0 ? limit : defaultValue;
    }

    /// <summary>
    /// Gets a setting for a file, lower-cased and trimmed.
    /// </summary>
    /// <param name="options">
    /// The analyzer options, which carry the .editorconfig settings.
    /// </param>
    /// <param name="tree">
    /// The file.
    /// </param>
    /// <param name="key">
    /// The setting's key.
    /// </param>
    /// <returns>
    /// The value, or <see langword="null"/> when the .editorconfig doesn't set the key for this file.
    /// </returns>
    internal static string? GetValue(AnalyzerOptions options, SyntaxTree tree, string key)
    {
        var settings = options.AnalyzerConfigOptionsProvider.GetOptions(tree);

        return settings.TryGetValue(key, out var value) ? value.Trim().ToLowerInvariant() : null;
    }

    /// <summary>
    /// Gets a value indicating whether the analysis runs inside Visual Studio.
    /// </summary>
    /// <param name="options">
    /// The analyzer options, which carry the MSBuild properties the package makes visible.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if Visual Studio runs the analysis; otherwise, <see langword="false"/>.
    /// </returns>
    internal static bool IsInsideVisualStudio(AnalyzerOptions options)
    {
        var settings = options.AnalyzerConfigOptionsProvider.GlobalOptions;

        return settings.TryGetValue(BuildingInsideVisualStudio, out var value) && String.Equals(value.Trim(), "true", StringComparison.OrdinalIgnoreCase);
    }

    #endregion Internal Methods
}
