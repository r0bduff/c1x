namespace Plans.Core.Units;

/// <summary>
/// Writes decimal inches the way a tape measure reads: <c>13 3/8"</c>, <c>114"</c>, <c>1/2"</c>.
/// The one display formatter for lengths (PE-D5); everything shown to a user goes through it.
/// </summary>
public static class InchFormatter
{
    private const int Sixteenths = 16;

    /// <summary>
    /// Rounds to the nearest 1/16" (midpoint away from zero), reduces the fraction and
    /// formats it. Rounding that reaches a whole inch carries into it (never <c>1 16/16"</c>).
    /// Works for every decimal value.
    /// </summary>
    public static string Format(decimal inches)
    {
        // Split off the whole inches first and round only the fraction, so nothing is
        // multiplied up and even decimal.MaxValue can't overflow. Rounding the magnitude
        // away from zero is the same as rounding the signed value away from zero.
        var magnitude = Math.Abs(inches);
        var whole = Math.Truncate(magnitude);
        var numerator = (int)Math.Round((magnitude - whole) * Sixteenths, MidpointRounding.AwayFromZero);

        if (numerator == Sixteenths)   // e.g. 1.96875 → 1 + 16/16 → carry to 2
        {
            whole += 1;
            numerator = 0;
        }

        if (whole == 0 && numerator == 0)
            return "0\"";   // also catches tiny negatives, so we never print "-0"

        var sign = inches < 0 ? "-" : "";

        if (numerator == 0)
            return $"{sign}{whole}\"";

        // 16 is a power of two, so reducing the fraction is just halving both parts.
        var denominator = Sixteenths;
        while (numerator % 2 == 0)
        {
            numerator /= 2;
            denominator /= 2;
        }

        return whole == 0
            ? $"{sign}{numerator}/{denominator}\""
            : $"{sign}{whole} {numerator}/{denominator}\"";
    }

    /// <summary>
    /// Writes a length in the given style (PE-D23): <see cref="LengthStyle.Cut"/> is exactly
    /// <see cref="Format(decimal)"/>; <see cref="LengthStyle.Size"/> is feet and inches.
    /// </summary>
    public static string Format(decimal inches, LengthStyle style) => style switch
    {
        LengthStyle.Cut => Format(inches),
        LengthStyle.Size => FormatSize(inches),
        _ => throw new ArgumentOutOfRangeException(nameof(style), style, "Not a length style."),
    };

    /// <summary>
    /// Feet and inches (PE-D24, CR-13 Req 2): <c>7' 7 1/2"</c>, <c>8'</c>, <c>7' 1/2"</c>; under
    /// 24" (after rounding to 1/16") it stays in inches, <c>23 1/2"</c>. Rounds before splitting,
    /// so the inches part is never <c>12"</c>.
    /// </summary>
    private static string FormatSize(decimal inches)
    {
        // Round the magnitude the same way Format does (fraction only, so nothing overflows).
        var magnitude = Math.Abs(inches);
        var whole = Math.Truncate(magnitude);
        var rounded = whole + Math.Round((magnitude - whole) * Sixteenths, MidpointRounding.AwayFromZero) / Sixteenths;

        if (rounded < 24)
            return Format(inches);

        var feet = Math.Truncate(rounded / 12);
        var rest = rounded - feet * 12;   // a whole number of sixteenths, under 12"
        var sign = inches < 0 ? "-" : "";

        return rest == 0 ? $"{sign}{feet}'" : $"{sign}{feet}' {Format(rest)}";
    }
}

/// <summary>How a length is written (PE-D23), picked by what the number is for.</summary>
public enum LengthStyle
{
    /// <summary>Inches, for anything you measure to cut: <c>81 1/2"</c> (ST-02).</summary>
    Cut,

    /// <summary>Feet and inches, for lengths you buy: <c>8'</c>, <c>10' 6"</c> (PE-D24).</summary>
    Size,
}
