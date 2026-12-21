namespace Plans.Core.Results;

/// <summary>A hinge about a positive world axis through an origin in inches.</summary>
/// <param name="Id">The id used by moving parts in the result.</param>
/// <param name="Axis">The world axis the hinge turns about.</param>
/// <param name="Origin">A world point on the axis, in inches.</param>
/// <param name="OpenAngle">Signed degrees by the right-hand rule, from -180 to 180, excluding zero.</param>
public sealed record Pivot(string Id, Axis Axis, Vec3 Origin, decimal OpenAngle);

/// <summary>A slide along a world axis, with a signed nonzero opening distance in inches.</summary>
public sealed record Slide(string Id, Axis Axis, decimal OpenDistance);
