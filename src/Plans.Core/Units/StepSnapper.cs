namespace Plans.Core.Units;

/// <summary>What snapping did to a typed value, so the user can be told (never a silent change).</summary>
public enum SnapNotice
{
    /// <summary>The value was already on the grid and in range.</summary>
    None,
    /// <summary>The value was moved to the nearest step.</summary>
    Snapped,
    /// <summary>The value was outside [min, max] and was moved to the nearest limit.</summary>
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
        var steps = Math.Round((raw - range.Min) / range.Step, MidpointRounding.AwayFromZero);
        var snapped = range.Min + steps * range.Step;
        var clamped = Math.Clamp(snapped, range.Min, range.Max);

        var notice = clamped != snapped ? SnapNotice.Clamped
                   : snapped != raw ? SnapNotice.Snapped
                   : SnapNotice.None;

        return new SnapResult(clamped, notice);
    }
}
