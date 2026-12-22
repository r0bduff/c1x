namespace Plans.Core.Results;

/// <summary>
/// An angle as a ratio, tan θ = <see cref="Rise"/> / <see cref="Run"/> (CR-29 Req 1), so sizes and
/// positions stay exact <c>decimal</c> (PE-D20). Used for a bevel's tilt off square, an angled end
/// cut and a turned part.
/// </summary>
public sealed record Slope
{
    private Slope(decimal rise, decimal run, bool isPitch)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(run);
        Rise = rise;
        Run = run;
        IsPitch = isPitch;
    }

    public decimal Rise { get; }

    /// <summary>Always &gt; 0.</summary>
    public decimal Run { get; }

    /// <summary>Made as a roof pitch, so angle text adds it: "14° (3 in 12)".</summary>
    public bool IsPitch { get; }

    /// <summary>For angles that come from the plan's own geometry.</summary>
    public static Slope FromRiseRun(decimal rise, decimal run) => new(rise, run, false);

    /// <summary>A roof pitch, e.g. 3 in 12.</summary>
    public static Slope FromPitch(decimal rise, decimal run) => new(rise, run, true);

    /// <summary>
    /// A saw angle from 0.1° to 89.9°: tan to 6 decimal places over 1. The only place the engine
    /// computes a tangent.
    /// </summary>
    public static Slope FromDegrees(decimal degrees)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(degrees, 0.1m);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(degrees, 89.9m);
        return new(Math.Round((decimal)Math.Tan((double)degrees * Math.PI / 180), 6), 1m, false);
    }
}
