using System.Text.Json.Serialization;
using Plans.Core.Results;

namespace Plans.Api.Contracts;

/// <summary>
/// One part of the model (ST-03 Req 1, ST-08 Req 3): every field of the Core part, plus its
/// world <c>size</c>, its <c>faceAxes</c> and display text for its three dimensions. Lengths are
/// decimal inches.
/// </summary>
public sealed record PartDto
{
    /// <summary>Unique within the result and stable across resizes, e.g. <c>upright-2-back</c>.</summary>
    public required string Id { get; init; }

    /// <summary>Shared by identical parts, e.g. <c>U-01</c>.</summary>
    public required string PartNumber { get; init; }

    public required string Name { get; init; }

    /// <summary>The builder's letter, e.g. <c>A</c> or <c>AA</c>; absent on reference parts.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Letter { get; init; }

    public required PartRole Role { get; init; }

    /// <summary>Stock id (e.g. <c>2x4</c>) for a cut part, or the reference object's id.</summary>
    public required string Stock { get; init; }

    public required decimal Length { get; init; }
    public required decimal Width { get; init; }
    public required decimal Thickness { get; init; }

    /// <summary>The minimum corner in world coordinates (Y up, origin at the floor, back-left).</summary>
    public required Vec3Dto Min { get; init; }

    /// <summary>Which part dimension runs along each world axis.</summary>
    public required OrientationDto Orientation { get; init; }

    /// <summary>An optional turn about one of the part's own axes.</summary>
    public required RotationDto? Rotation { get; init; }

    /// <summary>Holes, slots, clipped corners and bevels in the blank, placed on its face in (u, v).</summary>
    public required IReadOnlyList<CutDto> Cuts { get; init; }

    /// <summary>The cut list's words for the part's bevels and clips; absent when it has none or isn't a cut part.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CutNote { get; init; }

    public required Appearance Appearance { get; init; }
    public required AssembleStyle Assemble { get; init; }

    /// <summary><c>box</c>, or <c>cylinder</c>: round along the part's length, as wide as the smaller of width and thickness.</summary>
    public required PartShape Shape { get; init; }

    /// <summary>Catalog id for a tool part.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Tool { get; init; }

    /// <summary>The tool's front direction. An omitted facing means +z.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ToolFacing? Facing { get; init; }

    /// <summary>The 1-based assembly step that installs this part; null for a part that is always shown.</summary>
    public required int? Step { get; init; }

    /// <summary>Joins the boxes of one reference object, so it counts once; null for most parts.</summary>
    public required string? Group { get; init; }

    public required ContainerHintsDto? ContainerHints { get; init; }

    /// <summary>Id of the pivot or slide the part rides on. Absent for a fixed part.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MovesWith { get; init; }

    /// <summary>World offset in inches used only in the exploded view.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Vec3Dto? Explode { get; init; }

    /// <summary>World extent along X, Y and Z (computed).</summary>
    public required Vec3Dto Size { get; init; }

    /// <summary>The world axes of the face the cuts are placed on (computed).</summary>
    public required FaceAxesDto FaceAxes { get; init; }

    /// <summary>e.g. <c>46 1/2"</c>.</summary>
    public required string LengthText { get; init; }

    public required string WidthText { get; init; }
    public required string ThicknessText { get; init; }

    /// <summary>
    /// A part of a locked preview: its blank is already rounded, but a turned part's computed extent isn't, so
    /// <c>size</c> is rounded here too.
    /// </summary>
    public static PartDto Preview(Part part)
    {
        var dto = From(part);
        if (part.Shape == PartShape.Tool)
            return dto;

        static decimal Half(decimal inches) => Math.Round(inches * 2, MidpointRounding.AwayFromZero) / 2;
        var size = dto.Size;
        return dto with { Size = new(Half(size.X), Half(size.Y), Half(size.Z)) };
    }

    public static PartDto From(Part part) => new()
    {
        Id = part.Id,
        PartNumber = part.PartNumber,
        Name = part.Name,
        Letter = part.Letter,
        MovesWith = part.MovesWith,
        Explode = part.Explode is { } explode ? Vec3Dto.From(explode) : null,
        Role = part.Role,
        Stock = part.Stock,
        Length = part.Length,
        Width = part.Width,
        Thickness = part.Thickness,
        Min = Vec3Dto.From(part.Min),
        Orientation = new(part.Orientation.X, part.Orientation.Y, part.Orientation.Z),
        Rotation = part.Rotation is { } rotation ? new(rotation.Run, rotation.Rise, rotation.About) : null,
        Cuts = [.. part.Cuts.Select(cut => CutDto.From(part, cut))],
        CutNote = part.Role == PartRole.Cut ? CutNotes.For(part) : null,
        Appearance = part.Appearance,
        Assemble = part.Assemble,
        Shape = part.Shape,
        Tool = part.Tool,
        Facing = part.Facing,
        Step = part.Step,
        Group = part.Group,
        ContainerHints = part.ContainerHints is { } hints
            ? new(hints.LipHeight, hints.Rim, hints.BottomInsetX, hints.BottomInsetZ)
            : null,
        Size = Vec3Dto.From(part.Size),
        FaceAxes = new(part.FaceAxes.U, part.FaceAxes.V),
        LengthText = DisplayText.Inches(part.Length),
        WidthText = DisplayText.Inches(part.Width),
        ThicknessText = DisplayText.Inches(part.Thickness),
    };
}

/// <summary>Three components in world coordinates.</summary>
public sealed record Vec3Dto(decimal X, decimal Y, decimal Z)
{
    public static Vec3Dto From(Vec3 vec) => new(vec.X, vec.Y, vec.Z);
}

/// <summary>The part dimension (<c>length</c>, <c>width</c>, <c>thickness</c>) along each world axis.</summary>
public sealed record OrientationDto(PartDimension X, PartDimension Y, PartDimension Z);

/// <summary>The face's two world axes: u and v, the axes cuts are measured along.</summary>
public sealed record FaceAxesDto(Axis U, Axis V);

/// <summary>A turn about one of the part's own axes, given as a slope.</summary>
/// <param name="Run">Run along the turn plane's first axis.</param>
/// <param name="Rise">Signed rise toward the turn plane's second axis.</param>
/// <param name="About">The part dimension the turn leaves fixed. Defaults to thickness.</param>
public sealed record RotationDto(decimal Run, decimal Rise, PartDimension About = PartDimension.Thickness);

/// <summary>Visual-only shape hints for an upright container part.</summary>
public sealed record ContainerHintsDto(decimal LipHeight, decimal Rim, decimal BottomInsetX, decimal BottomInsetZ);

/// <summary>
/// A cut in a part's blank (PE-D6). A polymorphic type: <c>kind</c> says which (<c>hole</c>,
/// <c>slot</c>, <c>clip</c>, <c>bevel</c>), so a generated client gets a union it can switch on.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(HoleDto), "hole")]
[JsonDerivedType(typeof(SlotDto), "slot")]
[JsonDerivedType(typeof(ClipDto), "clip")]
[JsonDerivedType(typeof(BevelDto), "bevel")]
public abstract record CutDto
{
    public static CutDto From(Part part, Cut cut) => cut switch
    {
        Hole hole => new HoleDto(hole.U, hole.V, hole.Diameter),
        Slot slot => new SlotDto(slot.Edge, slot.Center, slot.Width, slot.Length),
        Clip clip => new ClipDto(clip.Corner, clip.DU, clip.DV, CutNotes.AngleText(part, clip)),
        Bevel bevel => new BevelDto(bevel.Edge, bevel.Slope.Rise, bevel.Slope.Run, bevel.LongFace, CutNotes.AngleText(bevel)),
        _ => throw new NotSupportedException($"Cut type {cut.GetType().Name} has no API shape."),
    };
}

/// <summary>A round hole through the thickness, centred at (u, v).</summary>
public sealed record HoleDto(decimal U, decimal V, decimal Diameter) : CutDto;

/// <summary>A U-slot opening from <c>edge</c>, its centre line at <c>center</c> along that edge.</summary>
public sealed record SlotDto(SlotEdge Edge, decimal Center, decimal Width, decimal Length) : CutDto;

/// <summary>
/// A triangular corner cut: <c>du</c> along u and <c>dv</c> along v from <c>corner</c>.
/// <c>angleText</c> is its angle off a square cut across the board, e.g. <c>22.5°</c>.
/// </summary>
public sealed record ClipDto(ClipCorner Corner, decimal DU, decimal DV, string AngleText) : CutDto;

/// <summary>
/// A wedge off along the whole of <c>edge</c>: the blade tilted <c>rise</c> over <c>run</c> off square,
/// the long point kept on <c>longFace</c>. <c>angleText</c> is the tilt, e.g. <c>45°</c>.
/// </summary>
public sealed record BevelDto(SlotEdge Edge, decimal Rise, decimal Run, LongFace LongFace, string AngleText) : CutDto;
