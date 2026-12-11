using System;
using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Lumberjack4.StyleCop.Analyzers;

/// <summary>
/// Passes a fix from an analyzer to the code fixes. The analyzer already knows exactly what the corrected text is, so
/// it stores it in the diagnostic's properties and the code fix simply applies it; the fix never repeats the analysis.
/// </summary>
internal static class FixProperties
{
    #region Internal Fields

    /// <summary>
    /// The key for the start of the text to replace.
    /// </summary>
    internal const string Start = "LsaStart";

    /// <summary>
    /// The key for the length of the text to replace.
    /// </summary>
    internal const string Length = "LsaLength";

    /// <summary>
    /// The key for the replacement text.
    /// </summary>
    internal const string Replacement = "LsaReplacement";

    /// <summary>
    /// The key for the line break a file should use (<c>\r\n</c>, <c>\n</c> or <c>\r</c>).
    /// </summary>
    internal const string NewLine = "LsaNewLine";

    /// <summary>
    /// The key for whether a file should have a byte order mark (<c>true</c> or <c>false</c>).
    /// </summary>
    internal const string ByteOrderMark = "LsaByteOrderMark";

    #endregion Internal Fields

    #region Internal Methods

    /// <summary>
    /// Creates the properties for a fix that replaces one span of text.
    /// </summary>
    /// <param name="span">
    /// The text to replace.
    /// </param>
    /// <param name="replacement">
    /// The text to put in its place.
    /// </param>
    /// <returns>
    /// The properties to attach to the diagnostic.
    /// </returns>
    internal static ImmutableDictionary<string, string?> Replace(TextSpan span, string replacement)
    {
        var properties = ImmutableDictionary.CreateBuilder<string, string?>();
        properties.Add(Start, Format(span.Start));
        properties.Add(Length, Format(span.Length));
        properties.Add(Replacement, replacement);

        return properties.ToImmutable();
    }

    /// <summary>
    /// Reads the replacement a diagnostic carries.
    /// </summary>
    /// <param name="diagnostic">
    /// The diagnostic.
    /// </param>
    /// <param name="span">
    /// The text to replace.
    /// </param>
    /// <param name="replacement">
    /// The text to put in its place.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the diagnostic carries a replacement; otherwise <see langword="false"/>.
    /// </returns>
    internal static bool TryGetReplacement(Diagnostic diagnostic, out TextSpan span, out string replacement)
    {
        span        = default;
        replacement = String.Empty;

        // All three properties must be present and well formed; anything else came from somewhere other than our analyzers.
        var properties = diagnostic.Properties;
        if (!properties.TryGetValue(Start, out var start) || !properties.TryGetValue(Length, out var length)) { return false; }

        if (!properties.TryGetValue(Replacement, out var text) || !TryParse(start, out var startValue) || !TryParse(length, out var lengthValue)) { return false; }

        span        = new TextSpan(startValue, lengthValue);
        replacement = text ?? String.Empty;

        return true;
    }

    #endregion Internal Methods

    #region Private Methods

    /// <summary>
    /// Reads a number written by <see cref="Format"/>.
    /// </summary>
    /// <param name="value">
    /// The property's value.
    /// </param>
    /// <param name="number">
    /// The number, or 0 when the value isn't one.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the value is a whole number; otherwise <see langword="false"/>.
    /// </returns>
    private static bool TryParse(string? value, out int number) => Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    /// <summary>
    /// Writes a number the way <see cref="TryGetReplacement"/> reads it back.
    /// </summary>
    /// <param name="value">
    /// The number.
    /// </param>
    /// <returns>
    /// The number in invariant digits.
    /// </returns>
    private static string Format(int value) => value.ToString(CultureInfo.InvariantCulture);

    #endregion Private Methods
}
