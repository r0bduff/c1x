using System.Text.Json.Serialization;
using Plans.Core.Results;

namespace Plans.Core.Reference;

/// <summary>A fixed tool's catalog dimensions in inches, in the tool's own space.</summary>
public sealed record ToolFootprint(
    [property: JsonRequired] decimal Width,
    [property: JsonRequired] decimal Height,
    [property: JsonRequired] decimal Depth);

/// <summary>The catalog data a plan can use to size and place a tool.</summary>
public sealed record ToolSpec(
    string Id, int Version, string Name, ToolFootprint Footprint, IReadOnlyDictionary<string, Vec3> Points)
{
    public Vec3 SizeFor(ToolFacing facing) => facing switch
    {
        ToolFacing.PositiveZ or ToolFacing.NegativeZ => new(Footprint.Width, Footprint.Height, Footprint.Depth),
        ToolFacing.PositiveX or ToolFacing.NegativeX => new(Footprint.Depth, Footprint.Height, Footprint.Width),
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, "Use one of the four horizontal directions."),
    };
}
