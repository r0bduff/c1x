using Plans.Core.Units;

namespace Plans.Core.Results;

/// <summary>
/// Turns a part within its own face plane, about its thickness axis, given as a slope (CR-A,
/// proposed in the ST-01 paper test §5.3). The blank's own u edge points <see cref="Run"/> along
/// <see cref="FaceAxes.U"/> and <see cref="Rise"/> along <see cref="FaceAxes.V"/>, so
/// tan θ = Rise / Run and −90° &lt; θ &lt; 90°. Only the ratio matters. A slope instead of an angle
/// keeps every calculation in <c>decimal</c> (no sine or cosine).
/// </summary>
public sealed record InPlaneRotation
{
    /// <param name="run">How far the blank's u edge runs along the first face axis; must be &gt; 0.</param>
    /// <param name="rise">How far it rises along the second face axis; must not be 0 (negative turns the other way).</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="run"/> ≤ 0 or <paramref name="rise"/> = 0.</exception>
    public InPlaneRotation(decimal run, decimal rise)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(run);
        ArgumentOutOfRangeException.ThrowIfZero(rise);

        Run = run;
        Rise = rise;
    }

    /// <summary>A turn given by saw angle, roof pitch or rise and run (CR-29).</summary>
    public InPlaneRotation(Slope slope)
        : this(slope.Run, slope.Rise)
    {
    }

    /// <summary>
    /// cos θ and sin θ of the turn (sin keeps the sign of <see cref="Rise"/>), from
    /// h = √(Run² + Rise²). Run and Rise are scaled to the larger of the two first, so huge
    /// values can't overflow.
    /// </summary>
    internal (decimal Cos, decimal Sin) CosSin()
    {
        var scale = Math.Max(Run, Math.Abs(Rise));
        var run = Run / scale;
        var rise = Rise / scale;
        var h = DecimalMath.Sqrt(run * run + rise * rise);
        return (run / h, rise / h);
    }

    /// <summary>Horizontal part of the slope, along the first face axis. Always &gt; 0.</summary>
    public decimal Run { get; }

    /// <summary>Vertical part of the slope, along the second face axis. Never 0.</summary>
    public decimal Rise { get; }
}
