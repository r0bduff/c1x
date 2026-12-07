namespace Plans.Core.Units;

/// <summary>
/// Math <c>System.Math</c> doesn't offer for <c>decimal</c>. Shared so every part of the engine
/// gets the same, deterministic answer without falling back to <c>double</c> (CR-A, ST-01 paper test M14).
/// </summary>
public static class DecimalMath
{
    /// <summary>
    /// Square root by Newton's method, to full decimal precision (about 28 significant digits).
    /// Deterministic: the same input always gives the same output. Perfect squares whose root is
    /// a short decimal (25, 0.0625, 15500.25) come out exact.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative.</exception>
    public static decimal Sqrt(decimal value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        if (value == 0m)
        {
            return 0m;
        }

        // Start at or above the root, so every Newton step moves down; stop when a step no
        // longer goes lower. Halving each term separately keeps x + value/x from overflowing
        // near decimal.MaxValue.
        var x = value >= 1m ? value : 1m;
        while (true)
        {
            var next = x / 2m + value / x / 2m;
            if (next >= x)
            {
                return x;
            }

            x = next;
        }
    }
}
