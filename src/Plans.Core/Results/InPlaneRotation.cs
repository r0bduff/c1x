using Plans.Core.Units;

namespace Plans.Core.Results;

/// <summary>
/// One turn about a part's own length, width or thickness axis, given as a slope.
/// Only the ratio matters. A slope keeps the geometry in <c>decimal</c>.
/// </summary>
public sealed record InPlaneRotation
{
    /// <param name="run">How far the blank runs along the turn plane's first axis; must be &gt; 0.</param>
    /// <param name="rise">How far it rises toward the turn plane's second axis; must not be 0 (negative turns the other way).</param>
    /// <param name="about">The part dimension whose axis the turn leaves fixed.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="run"/> ≤ 0 or <paramref name="rise"/> = 0.</exception>
    public InPlaneRotation(decimal run, decimal rise, PartDimension about = PartDimension.Thickness)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(run);
        ArgumentOutOfRangeException.ThrowIfZero(rise);

        if (!Enum.IsDefined(about))
        {
            throw new ArgumentOutOfRangeException(nameof(about), about, "Not a part dimension.");
        }

        Run = run;
        Rise = rise;
        About = about;
    }

    /// <summary>A turn given by saw angle, roof pitch or rise and run (CR-29).</summary>
    public InPlaneRotation(Slope slope, PartDimension about = PartDimension.Thickness)
        : this(slope.Run, slope.Rise, about)
    {
    }

    /// <summary>The part dimension whose axis the blank turns about.</summary>
    public PartDimension About { get; }

    /// <summary>The ordered world axes a positive rise turns from and toward (CR-36 Req 1).</summary>
    internal (Axis U, Axis V) Plane(Orientation orientation) => About switch
    {
        PartDimension.Length => (orientation.AxisOf(PartDimension.Width), orientation.ThicknessAxis),
        PartDimension.Width => (orientation.ThicknessAxis, orientation.AxisOf(PartDimension.Length)),
        _ => (orientation.FaceAxes.U, orientation.FaceAxes.V),
    };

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

    /// <summary>Horizontal part of the slope, along the turn plane's first axis. Always &gt; 0.</summary>
    public decimal Run { get; }

    /// <summary>Vertical part of the slope, along the turn plane's second axis. Never 0.</summary>
    public decimal Rise { get; }
}
