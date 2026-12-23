namespace Plans.Core.Results;

/// <summary>
/// What a part is for: <see cref="Cut"/> = lumber or sheet you cut; <see cref="Reference"/> = shown, not built (a tote,
/// a drill); <see cref="Hardware"/> = bought and fastened in (a hinge, a caster); <see cref="Context"/> = shown so the
/// build makes sense, never bought or built (the wall, the studs) (CR-30).
/// </summary>
public enum PartRole
{
    Cut,
    Reference,
    Hardware,
    Context,
}

/// <summary>Plan-agnostic look for the generic viewer (PE-D8).</summary>
public enum Appearance
{
    Lumber,
    LumberTreated,
    Sheet,
    Container,
    ReferenceBody,
    ReferenceAccent,

    /// <summary>Reference and hardware parts (CR-38).</summary>
    Metal,

    /// <summary>Context only: a light outline the viewer draws faint (CR-30).</summary>
    Wall,

    /// <summary>A cut glazing panel the viewer draws see-through (CR-30).</summary>
    Clear,

    Mdf,
    Laminate,
    BrightMetal,
}

/// <summary>
/// The solid inside a part's blank (CR-30). A <see cref="Cylinder"/> is round along the part's length;
/// its diameter is the smaller of width and thickness.
/// </summary>
public enum PartShape
{
    Box,
    Cylinder,
    Tool,
}

/// <summary>How the viewer brings a part in when the model loads (PE-D8).</summary>
public enum AssembleStyle
{
    Grow,
    Drop,
    SlideIn,
}

/// <summary>
/// Visual-only shape hints for a <see cref="Appearance.Container"/> part, in world axes. They
/// apply only to a container standing upright (its thickness, i.e. height, along Y); the checker
/// flags a sideways or turned container.
/// </summary>
public sealed record ContainerHints(decimal LipHeight, decimal Rim, decimal BottomInsetX, decimal BottomInsetZ);

/// <summary>A shared sheet blank, identified within its stock. Dimensions are in inches.</summary>
public sealed record SheetBlank(string Id, decimal Width, decimal Length);

/// <summary>
/// One rectangular blank in a plan's result (ST-03 Req 1, PE-D6). Lengths are decimal inches.
/// The cut list and optimizer use the blank (<see cref="Length"/> × <see cref="Width"/> ×
/// <see cref="Thickness"/>); the viewer and guide also use <see cref="Cuts"/>.
/// </summary>
public sealed record Part
{
    private readonly IReadOnlyList<Cut> _cuts = [];

    /// <summary>Unique within a result and stable across resizes, e.g. <c>upright-2-back</c>.</summary>
    public required string Id { get; init; }

    /// <summary>Shared by identical parts (PE-D7), e.g. <c>U-01</c>.</summary>
    public required string PartNumber { get; init; }

    public required string Name { get; init; }

    /// <summary>
    /// The builder's letter (CR-22), e.g. <c>A</c>: set by the engine from the plan's declared
    /// <see cref="Engine.IPlanGenerator.PartLetters"/> on every cut part, and null on reference parts.
    /// A plan never sets it itself.
    /// </summary>
    public string? Letter { get; init; }

    public required PartRole Role { get; init; }

    /// <summary>Stock id (e.g. <c>2x4</c>) for a cut part, or the reference object's id (e.g. a tote model).</summary>
    public required string Stock { get; init; }

    /// <summary>Along the grain: a board's length, a sheet's face grain. Not necessarily the longest side (CR-C).</summary>
    public required decimal Length { get; init; }

    public required decimal Width { get; init; }

    public required decimal Thickness { get; init; }

    /// <summary>For sheet layout only. Parts sharing a blank also share its part number and letter.</summary>
    public SheetBlank? SheetBlank { get; init; }

    /// <summary>
    /// The minimum corner in world coordinates: of the blank, or for a turned part (CR-A) of its
    /// bounding box. The blank's centre is always <c>Min + Size / 2</c>.
    /// </summary>
    public required Vec3 Min { get; init; }

    public required Orientation Orientation { get; init; }

    /// <summary>
    /// Optional turn about one of the part's own axes. Like <see cref="Min"/>, the turn is
    /// placement and does not affect part numbering.
    /// </summary>
    public InPlaneRotation? Rotation { get; init; }

    /// <summary>The cuts in this blank; may be empty. The list is copied, so it can't change after construction.</summary>
    public IReadOnlyList<Cut> Cuts
    {
        get => _cuts;
        init => _cuts = Immutable.Copy(value);
    }

    public required Appearance Appearance { get; init; }

    public required AssembleStyle Assemble { get; init; }

    public PartShape Shape { get; init; }

    /// <summary>Catalog id for a tool part.</summary>
    public string? Tool { get; init; }

    /// <summary>The front direction of a tool part. An omitted facing means +Z.</summary>
    public ToolFacing? Facing { get; init; }

    /// <summary>
    /// The 1-based number of the assembly step that installs this part; null for a part that is always shown (CR-30):
    /// every context part, and hardware no step fastens.
    /// </summary>
    public required int? Step { get; init; }

    /// <summary>Joins the boxes of one reference object (a drill = head, handle, battery) so it counts once (PE-D8, CR-B).</summary>
    public string? Group { get; init; }

    public ContainerHints? ContainerHints { get; init; }

    /// <summary>Id of the pivot or slide this part rides on. Its placement is the closed pose.</summary>
    public string? MovesWith { get; init; }

    /// <summary>World offset in inches used only in the exploded view.</summary>
    public Vec3? Explode { get; init; }

    /// <summary>The world axes of the part's face (its u and v), from <see cref="Orientation"/>.</summary>
    public FaceAxes FaceAxes => Orientation.FaceAxes;

    /// <summary>
    /// World extent of the blank after placement. With a, b the dimensions in the turn plane,
    /// c = Run / h, s = |Rise| / h, h = √(Run² + Rise²), the two extents are a·c + b·s and
    /// a·s + b·c. The third extent stays fixed.
    /// </summary>
    public Vec3 Size
    {
        get
        {
            var blank = new Vec3(DimensionValue(Orientation.X), DimensionValue(Orientation.Y), DimensionValue(Orientation.Z));
            if (Rotation is null)
            {
                return blank;
            }

            var (u, v) = Rotation.Plane(Orientation);
            var (a, b) = (blank.Along(u), blank.Along(v));
            var (c, sin) = Rotation.CosSin();
            var s = Math.Abs(sin);
            var alongU = a * c + b * s;
            var alongV = a * s + b * c;

            decimal Extent(Axis axis) => axis == u ? alongU : axis == v ? alongV : blank.Along(axis);
            return new Vec3(Extent(Axis.X), Extent(Axis.Y), Extent(Axis.Z));
        }
    }

    /// <summary>
    /// The blank's face before any turn: the dimension along <see cref="FaceAxes.U"/> and the one
    /// along <see cref="FaceAxes.V"/>. Cuts are placed and checked in this frame.
    /// </summary>
    internal (decimal U, decimal V) FaceSize =>
        (DimensionValue(Orientation.Along(FaceAxes.U)), DimensionValue(Orientation.Along(FaceAxes.V)));

    /// <summary>The value of one of this part's blank dimensions.</summary>
    public decimal DimensionValue(PartDimension dimension) => dimension switch
    {
        PartDimension.Length => Length,
        PartDimension.Width => Width,
        PartDimension.Thickness => Thickness,
        _ => throw new ArgumentOutOfRangeException(nameof(dimension), dimension, "Not a part dimension."),
    };
}
