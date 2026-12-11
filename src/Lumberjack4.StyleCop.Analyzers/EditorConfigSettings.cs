using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Reads the .editorconfig settings the rules depend on, so each project can choose its own limits. The standard key
/// <c>charset</c> is used where it applies. When a key isn't set, the rules fall back to the house style's values. It
/// also reads the one MSBuild property the package makes visible to analyzers.
/// </summary>
internal static class EditorConfigSettings
{
    #region Internal Fields

    /// <summary>
    /// The standard key for a file's character set (<c>utf-8</c> or <c>utf-8-bom</c>).
    /// </summary>
    internal const string Charset = "charset";

    /// <summary>
    /// The key for the MSBuild property <c>BuildingInsideVisualStudio</c>, which is <c>true</c> in every build Visual
    /// Studio runs, including the background builds behind its live analysis. The package's
    /// <c>build/Lumberjack4.StyleCop.Analyzers.props</c> makes it visible to analyzers.
    /// </summary>
    internal const string BuildingInsideVisualStudio = "build_property.BuildingInsideVisualStudio";

    /// <summary>
    /// The house style's character set, used when <see cref="Charset"/> isn't set.
    /// </summary>
    internal const string DefaultCharset = "utf-8-bom";

    #endregion Internal Fields

    #region Internal Methods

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
