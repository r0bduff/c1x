namespace Plans.Core.Results;

/// <summary>What a part is for: <see cref="Cut"/> = lumber or sheet you cut; <see cref="Reference"/> = shown, not built (a tote, a drill).</summary>
public enum PartRole
{
    Cut,
    Reference,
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
/// flags any other orientation (CR-C).
/// </summary>
public sealed record ContainerHints(decimal LipHeight, decimal Rim, decimal BottomInsetX, decimal BottomInsetZ);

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

    /// <summary>
    /// The minimum corner in world coordinates: of the blank, or for a turned part (CR-A) of its
    /// bounding box. The blank's centre is always <c>Min + Size / 2</c>.
    /// </summary>
    public required Vec3 Min { get; init; }

    public required Orientation Orientation { get; init; }

    /// <summary>
    /// Optional turn within the face plane (CR-A, proposed). <c>null</c> = not turned: the part
    /// behaves exactly as an axis-aligned blank. Placement only, like <see cref="Min"/>: not part of
    /// the part's identity for numbering.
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

    /// <summary>The 1-based number of the assembly step that installs this part.</summary>
    public required int Step { get; init; }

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
    /// World extent: the blank's, or for a turned part (CR-A) its bounding box. With a, b = the
    /// dimensions on the face axes, h = √(Run² + Rise²), c = Run / h, s = |Rise| / h: size along u =
    /// a·c + b·s, along v = a·s + b·c, along the thickness axis = thickness. A turned size isn't an
    /// exact decimal in general (it needs a square root); it is correct to about 1e-20".
    /// </summary>
    public Vec3 Size
    {
        get
        {
            var sizeX = DimensionValue(Orientation.X);
            var sizeY = DimensionValue(Orientation.Y);
            var sizeZ = DimensionValue(Orientation.Z);
            if (Rotation is null)
            {
                return new Vec3(sizeX, sizeY, sizeZ);
            }

            var (a, b) = FaceSize;
            var (c, sin) = Rotation.CosSin();
            var s = Math.Abs(sin);
            var alongU = a * c + b * s;
            var alongV = a * s + b * c;

            return Orientation.ThicknessAxis switch
            {
                Axis.X => new Vec3(sizeX, alongU, alongV),
                Axis.Y => new Vec3(alongU, sizeY, alongV),
                _ => new Vec3(alongU, alongV, sizeZ),
            };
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
