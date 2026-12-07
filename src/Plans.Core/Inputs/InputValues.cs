using System.Globalization;

namespace Plans.Core.Inputs;

/// <summary>
/// How input values are read from text and written back as text. One place, so parsing,
/// <c>VisibleWhen</c> comparisons, notices and the canonical form can't disagree.
/// Always invariant culture: a URL means the same thing on every server.
/// </summary>
internal static class InputValues
{
    // Digits, one optional decimal point, an optional leading sign. No thousands separators,
    // exponents, currency or the culture's own decimal comma.
    private const NumberStyles NumberStyle = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

    // decimal's scale is at most 28 digits, so this writes every value with no trailing zeros.
    private const string NumberFormat = "0.############################";

    /// <summary>Reads <c>0.75</c>, <c>.75</c>, <c>0.750</c>, <c>-1</c>; false for anything else, or too large for decimal.</summary>
    public static bool TryParseNumber(string text, out decimal value) =>
        decimal.TryParse(text, NumberStyle, CultureInfo.InvariantCulture, out value);

    /// <summary>Reads <c>true</c> / <c>false</c> in any letter case; nothing else (not <c>1</c>, <c>yes</c>).</summary>
    public static bool TryParseBool(string text, out bool value) => bool.TryParse(text, out value);

    /// <summary>Invariant culture, no trailing zeros: <c>0.75</c>, <c>5</c>, never <c>-0</c>.</summary>
    public static string FormatNumber(decimal value) =>
        value == 0 ? "0" : value.ToString(NumberFormat, CultureInfo.InvariantCulture);

    public static string FormatBool(bool value) => value ? "true" : "false";

    /// <summary>The canonical text of a normalized single value (number, bool, choice or catalog id).</summary>
    public static string Format(object value) => value switch
    {
        decimal number => FormatNumber(number),
        bool flag => FormatBool(flag),
        string text => text,
        _ => throw new ArgumentException($"Not a single input value: {value.GetType().Name}.", nameof(value)),
    };
}
