namespace Plans.Core.Units;

/// <summary>What snapping did to a typed value, so the user can be told (never a silent change).</summary>
public enum SnapNotice
{
    /// <summary>The value was already on the grid and in range.</summary>
    None,
    /// <summary>The value was moved to the nearest step.</summary>
    Snapped,
    /// <summary>
    /// The snapped value fell outside [min, max] and was moved to the nearest limit.
    /// (A raw value just past a limit that snaps onto it reports <see cref="Snapped"/>, per ST-02 Req 3.3.)
    /// </summary>
    Clamped,
}

/// <summary>The value to use, and what happened to get there.</summary>
public readonly record struct SnapResult(decimal Value, SnapNotice Notice);

/// <summary>
/// A numeric input's allowed values: <c>Min</c>, <c>Min + Step</c>, … up to <c>Max</c>.
/// A bad range is a bug in a plan's definition, not user error, so it throws.
/// </summary>
public sealed record StepRange
{
    public StepRange(decimal min, decimal max, decimal step)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(step);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(min, max);

        bool onGrid;
        try
        {
            // Every value Snap can compute lies within these, so if they fit in a decimal,
            // Snap can't overflow for this range. Real plan ranges are nowhere near the limit.
            _ = min - step;
            _ = max + step;
            _ = (max - min) / step + 1;
            onGrid = (max - min) % step == 0;
        }
        catch (OverflowException)
        {
            throw new ArgumentOutOfRangeException(nameof(max), max,
                $"Range {min}..{max} by {step} is too large for decimal arithmetic.");
        }

        if (!onGrid)
            throw new ArgumentOutOfRangeException(nameof(max), max,
                $"Max must be Min + a whole number of steps ({min} + k × {step}).");
        Min = min;
        Max = max;
        Step = step;
    }

    public decimal Min { get; }
    public decimal Max { get; }
    public decimal Step { get; }
}

/// <summary>Moves a typed value onto its input's step grid and into range (PE-D4).</summary>
public static class StepSnapper
{
    /// <summary>
    /// Snaps to the grid anchored at <c>Min</c> (midpoint away from zero), then clamps to
    /// [Min, Max]. Clamping wins the notice when both happen.
    /// </summary>
    public static SnapResult Snap(decimal raw, StepRange range)
    {
        // Anything more than one step past a limit snaps beyond it and gets clamped either
        // way, so capping it there changes no result. It keeps the arithmetic below from
        // overflowing on absurd values (raw values come from URLs).
        var bounded = Math.Clamp(raw, range.Min - range.Step, range.Max + range.Step);

        var steps = Math.Round((bounded - range.Min) / range.Step, MidpointRounding.AwayFromZero);
        var snapped = range.Min + steps * range.Step;
        var clamped = Math.Clamp(snapped, range.Min, range.Max);

        var notice = clamped != snapped ? SnapNotice.Clamped
                   : snapped != raw ? SnapNotice.Snapped
                   : SnapNotice.None;

        return new SnapResult(clamped, notice);
    }
}
