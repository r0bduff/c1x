using Plans.Core.Reference;

namespace Plans.Data.Reference;

/// <summary>The stored tool document served by the API.</summary>
public sealed record ToolFile
{
    public required string Id { get; init; }
    public required int Version { get; init; }
    public required string Name { get; init; }
    public required string Notes { get; init; }
    public required ToolFootprint Footprint { get; init; }
    public string? Origin { get; init; }
    public Dictionary<string, decimal[]>? Points { get; init; }

    /// <summary>
    /// The finished model to draw instead of <see cref="Pieces"/>, a .glb on this site as big as the footprint. A changed
    /// model gets a new file name, so a browser never keeps an old one.
    /// </summary>
    public string? Model { get; init; }

    /// <summary>
    /// How the model is turned to make this tool, in degrees about X, Y and Z (about Z first, then X, then Y), e.g. one
    /// hanging nose down. The footprint and points are the turned tool's.
    /// </summary>
    public decimal[]? Turn { get; init; }

    public required ToolPiece[] Pieces { get; init; }
}

public sealed record ToolPiece
{
    public required string Id { get; init; }
    public required string Shape { get; init; }
    public required decimal[] Min { get; init; }
    public required decimal[] Size { get; init; }
    public required string Color { get; init; }
    public decimal? Metalness { get; init; }
    public decimal? Roughness { get; init; }
    public decimal? Opacity { get; init; }
    public decimal? Radius { get; init; }
    public string? Axis { get; init; }
    public ToolProfile? Profile { get; init; }
}

public sealed record ToolProfile
{
    public required string Plane { get; init; }
    public required decimal[][] Points { get; init; }
    public required decimal[][][] Holes { get; init; }
}
