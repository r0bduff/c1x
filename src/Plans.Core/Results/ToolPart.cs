using System.Text.Json.Serialization;
using Plans.Core.Reference;

namespace Plans.Core.Results;

/// <summary>Which world direction a tool's front points, with +Z facing the builder.</summary>
public enum ToolFacing
{
    [JsonStringEnumMemberName("+z")]
    PositiveZ,
    [JsonStringEnumMemberName("-z")]
    NegativeZ,
    [JsonStringEnumMemberName("+x")]
    PositiveX,
    [JsonStringEnumMemberName("-x")]
    NegativeX,
}

public static class ToolPart
{
    /// <summary>Places one catalog tool using its turned footprint and the blank's low corner.</summary>
    public static Part Place(
        ReferenceValues reference, string tool, Vec3 min, string id, string partNumber, string name,
        AssembleStyle assemble, int step, ToolFacing facing = ToolFacing.PositiveZ,
        string? group = null, Vec3? explode = null, string? movesWith = null)
    {
        if (!reference.Tools.TryGetValue(tool, out var spec))
            throw new InvalidOperationException($"Tool '{tool}' wasn't resolved. Declare it in the plan's ToolIds.");

        var size = spec.SizeFor(facing);
        return new Part
        {
            Id = id,
            PartNumber = partNumber,
            Name = name,
            Role = PartRole.Reference,
            Stock = tool,
            Length = size.X,
            Width = size.Z,
            Thickness = size.Y,
            Min = min,
            Orientation = new(PartDimension.Length, PartDimension.Thickness, PartDimension.Width),
            Shape = PartShape.Tool,
            Tool = tool,
            Facing = facing,
            Appearance = Appearance.ReferenceBody,
            Assemble = assemble,
            Step = step,
            Group = group,
            Explode = explode,
            MovesWith = movesWith,
        };
    }
}
