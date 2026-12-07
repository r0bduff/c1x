namespace Plans.Core.Results;

/// <summary>
/// Which of a part's dimensions runs along each world axis (ST-03 Req 1). Each dimension is
/// used exactly once; anything else can't be constructed (ST-03.AC2), because it would be a
/// bug in the plan, not something a user typed.
/// </summary>
public sealed record Orientation
{
    /// <param name="x">The part dimension that runs along world X.</param>
    /// <param name="y">The part dimension that runs along world Y (up).</param>
    /// <param name="z">The part dimension that runs along world Z (out of the wall).</param>
    /// <exception cref="ArgumentException">A dimension is used twice, or isn't a defined value.</exception>
    public Orientation(PartDimension x, PartDimension y, PartDimension z)
    {
        if (!Enum.IsDefined(x) || !Enum.IsDefined(y) || !Enum.IsDefined(z) || x == y || y == z || x == z)
        {
            throw new ArgumentException(
                $"An orientation must use Length, Width and Thickness once each; got X: {x}, Y: {y}, Z: {z}.");
        }

        X = x;
        Y = y;
        Z = z;
    }

    /// <summary>The part dimension along world X.</summary>
    public PartDimension X { get; }

    /// <summary>The part dimension along world Y.</summary>
    public PartDimension Y { get; }

    /// <summary>The part dimension along world Z.</summary>
    public PartDimension Z { get; }

    /// <summary>The part dimension that runs along <paramref name="axis"/>.</summary>
    public PartDimension Along(Axis axis) => axis switch
    {
        Axis.X => X,
        Axis.Y => Y,
        Axis.Z => Z,
        _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, "Not a world axis."),
    };

    /// <summary>The world axis that <paramref name="dimension"/> runs along.</summary>
    public Axis AxisOf(PartDimension dimension) =>
        X == dimension ? Axis.X
        : Y == dimension ? Axis.Y
        : Axis.Z;

    /// <summary>The world axis the part's thickness runs along (the axis a turned part turns about).</summary>
    public Axis ThicknessAxis => AxisOf(PartDimension.Thickness);

    /// <summary>The two world axes other than the thickness axis, in X → Y → Z order: the part's u and v.</summary>
    public FaceAxes FaceAxes => ThicknessAxis switch
    {
        Axis.X => new FaceAxes(Axis.Y, Axis.Z),
        Axis.Y => new FaceAxes(Axis.X, Axis.Z),
        _ => new FaceAxes(Axis.X, Axis.Y),
    };
}
