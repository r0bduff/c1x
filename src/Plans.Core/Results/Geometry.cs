namespace Plans.Core.Results;

/// <summary>A world axis. Y is up, X runs along the wall to the right, Z points out into the room (CLAUDE.md §4.4).</summary>
public enum Axis
{
    X,
    Y,
    Z,
}

/// <summary>
/// One of a part's three blank dimensions. <see cref="Length"/> runs along the grain (a board's
/// length; a sheet's face grain), so it is not necessarily the longest side (CR-C).
/// </summary>
public enum PartDimension
{
    Length,
    Width,
    Thickness,
}

/// <summary>A point or extent in world inches (ST-03 Req 1).</summary>
public readonly record struct Vec3(decimal X, decimal Y, decimal Z)
{
    /// <summary>The component along one world axis.</summary>
    public decimal Along(Axis axis) => axis switch
    {
        Axis.X => X,
        Axis.Y => Y,
        Axis.Z => Z,
        _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, "Not a world axis."),
    };
}

/// <summary>
/// The two world axes of a part's face: the axes other than its thickness axis, in X → Y → Z
/// order. <see cref="U"/> and <see cref="V"/> are the axes cuts are measured along (PE-D6).
/// For a turned part they name the plane it is turned in (CR-A).
/// </summary>
public readonly record struct FaceAxes(Axis U, Axis V);
