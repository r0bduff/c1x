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
}
