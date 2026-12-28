using System.Collections.ObjectModel;

namespace Plans.Core.Results;

/// <summary>Unit a hardware quantity is counted in.</summary>
public enum HardwareUnit
{
    /// <summary><c>each</c></summary>
    Each,

    /// <summary><c>ft</c></summary>
    Feet,
}

/// <summary>A purchased item (screws, lag bolts, casters) with its quantity (ST-03 Req 1).</summary>
public sealed record HardwareItem(string Code, string Name, int Quantity, HardwareUnit Unit, string? Note = null);

/// <summary>One assembly step: the part numbers and hardware it uses (ST-03 Req 1), and from CR-21 its phase and words.</summary>
public sealed record AssemblyStep
{
    private readonly IReadOnlyList<string> _partNumbers = [];
    private readonly IReadOnlyList<string> _hardwareCodes = [];
    private readonly IReadOnlyList<string> _worksOn = [];

    /// <summary>1-based; steps are numbered 1…n without gaps.</summary>
    public required int Number { get; init; }

    /// <summary>Text-template key for the step's wording.</summary>
    public required string TitleKey { get; init; }

    public required string Title { get; init; }

    /// <summary>Camera direction for this step. Null uses the plan's default view.</summary>
    public Vec3? View { get; init; }

    /// <summary>Part numbers installed in this step; may be empty (e.g. "attach to the wall").</summary>
    public IReadOnlyList<string> PartNumbers
    {
        get => _partNumbers;
        init => _partNumbers = Immutable.Copy(value);
    }

    /// <summary>Codes of the <see cref="HardwareItem"/>s used in this step.</summary>
    public IReadOnlyList<string> HardwareCodes
    {
        get => _hardwareCodes;
        init => _hardwareCodes = Immutable.Copy(value);
    }

    /// <summary>How many of each code this step uses, for a plan that counts them.</summary>
    public IReadOnlyDictionary<string, int> HardwareCounts { get; init; } = ReadOnlyDictionary<string, int>.Empty;

    /// <summary>Phase title, 1 to 3 words ("Cut", "Frames"); steps of one phase are consecutive (CR-21). Null until the plan declares phases.</summary>
    public string? Phase { get; init; }

    /// <summary>1 to 3 sentences of plain ASCII, up to 300 characters, in the Cut style (CR-21). Null until the plan declares captions.</summary>
    public string? Caption { get; init; }

    /// <summary>An optional quick test the builder can do now, with what passing looks like; up to 200 characters (CR-21).</summary>
    public string? Check { get; init; }

    /// <summary>An optional safety line; up to 200 characters (CR-21).</summary>
    public string? Caution { get; init; }

    /// <summary>An optional shortcut or reason that helps, one line; up to 200 characters.</summary>
    public string? Tip { get; init; }

    /// <summary>How many people the step needs, 1 or 2 (CR-21).</summary>
    public int People { get; init; } = 1;

    /// <summary>Whether this step fastens a wall-hung build to the wall (CR-32).</summary>
    public bool Anchor { get; init; }

    /// <summary>Ids of parts the step works on without installing them (a cut, a mark, a test fit) (CR-21).</summary>
    public IReadOnlyList<string> WorksOn
    {
        get => _worksOn;
        init => _worksOn = Immutable.Copy(value);
    }

    private readonly IReadOnlyList<Part>? _layout;

    /// <summary>
    /// Parts drawn instead of the build for this step only (CR-40), e.g. plywood laid flat while it is cut. Null draws
    /// the build. They are never counted or checked as parts, so each is kept as a context part with no step or movement.
    /// </summary>
    public IReadOnlyList<Part>? Layout
    {
        get => _layout;
        init => _layout = value is null ? null : Immutable.Copy(value.Select(p =>
            p with { Role = PartRole.Context, Step = null, Explode = null, MovesWith = null }));
    }

    /// <summary>Short lines the caption points at ("the heights below"), read as a list (PE-D40).</summary>
    public IReadOnlyList<string> Lines { get; init; } = [];

    /// <summary>What this step's picture shows. Null for a plan whose steps don't describe their pictures (PE-D40).</summary>
    public StepPicture? Picture { get; init; }
}

/// <summary>
/// What every plan's generator returns (ST-03 Req 1): the same shape for every plan, so the
/// viewer, cut list and guide never need plan-specific code.
/// </summary>
/// <remarks>
/// Like every result record that holds a list (<see cref="Part"/>, <see cref="AssemblyStep"/>,
/// <see cref="TableSummaryValue"/>, <see cref="ValidationMessage"/>), the compiler-generated
/// <c>Equals</c> compares those lists by reference, so two separately generated results are never
/// <c>==</c>. Compare their contents (as the tests' <c>PlanResultChecker</c> does for cuts).
/// </remarks>
public sealed record PlanResult
{
    private readonly IReadOnlyList<Part> _parts = [];
    private readonly IReadOnlyList<HardwareItem> _hardware = [];
    private readonly IReadOnlyList<AssemblyStep> _steps = [];
    private readonly IReadOnlyList<SummaryValue> _summary = [];
    private readonly IReadOnlyList<Pivot> _pivots = [];
    private readonly IReadOnlyList<Slide> _slides = [];
    private readonly IReadOnlyList<GlanceFact> _glance = [];
    private readonly IReadOnlyList<AssemblyNote> _assembly = [];

    public IReadOnlyList<Part> Parts
    {
        get => _parts;
        init => _parts = Immutable.Copy(value);
    }

    public IReadOnlyList<HardwareItem> Hardware
    {
        get => _hardware;
        init => _hardware = Immutable.Copy(value);
    }

    public IReadOnlyList<AssemblyStep> Steps
    {
        get => _steps;
        init => _steps = Immutable.Copy(value);
    }

    public IReadOnlyList<SummaryValue> Summary
    {
        get => _summary;
        init => _summary = Immutable.Copy(value);
    }

    public IReadOnlyList<Pivot> Pivots
    {
        get => _pivots;
        init => _pivots = Immutable.Copy(value);
    }

    public IReadOnlyList<Slide> Slides
    {
        get => _slides;
        init => _slides = Immutable.Copy(value);
    }

    public IReadOnlyList<GlanceFact> Glance
    {
        get => _glance;
        init => _glance = Immutable.Copy(value);
    }

    public IReadOnlyList<AssemblyNote> Assembly
    {
        get => _assembly;
        init => _assembly = Immutable.Copy(value);
    }

    /// <summary>
    /// The true overall size of the build (CR-11): the box that holds every part's finished shape,
    /// cut, reference and hardware alike; context parts (CR-30) are left out. A part turned about
    /// thickness counts by its clipped outline, so this can be smaller than the union of
    /// the parts' <see cref="Part.Min"/> and <see cref="Part.Size"/>. Moving parts are measured in
    /// their generated closed pose. <c>null</c> when there are no parts to measure.
    /// </summary>
    public PlanExtent? Extent => Parts.All(p => p.Role == PartRole.Context)
        ? null
        : PlanExtent.Union(Parts.Where(p => p.Role != PartRole.Context).Select(FinishedOutline.BoundsOf));

    /// <summary>The height a drawing marks, when something the build only holds stands taller than the build itself.</summary>
    public decimal? Top { get; init; }

    /// <summary>Where that height is measured from, for a build with things hanging below it. Null: the lowest part.</summary>
    public decimal? Foot { get; init; }

    /// <summary>
    /// How many of a part number the build has (CR-B): each distinct <see cref="Part.Group"/> counts
    /// once ("6 drills", not 18 boxes) and each ungrouped part counts once. 0 if no part has the number.
    /// </summary>
    public int QuantityOf(string partNumber) => QuantityOf(Parts.Where(p => p.PartNumber == partNumber));

    /// <summary>How many things these parts are, counted the same way.</summary>
    internal static int QuantityOf(IEnumerable<Part> parts) =>
        parts.DistinctBy(p => (p.Group, p.Group is null ? p.Id : null)).Count();
}
