using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Shopping;
using Plans.Core.Units;
using Keys = Plans.Core.Plans.FileCabinetWorkbench.FileCabinetWorkbenchInputs.Keys;

namespace Plans.Core.Plans.FileCabinetWorkbench;

/// <summary>
/// <c>file-cabinet-workbench@2</c> (FC-D58 to FC-D61): the box's sides stand on its bottom and carry its top, every cut
/// lands on an eighth, the counter's height is chosen instead of the base's, three kinds of screw do the whole build, and
/// each step describes its picture. Version 1 stays for builds saved on it.
/// </summary>
public sealed class FileCabinetWorkbenchV2 : FileCabinetWorkbenchV1, IPlanGenerator
{
    public const string CabinetPlywood = "cabinet-plywood-3-4";
    internal const string Saw = "miter-saw", Vac = "shop-vac", Sawhorse = "sawhorse";

    /// <summary>From no feet, the frame on the floor, to the tallest feet the plan uses.</summary>
    private const decimal LowestBase = 3.5m, HighestBase = 12m;

    public override PlanIdentity Identity { get; } = new FileCabinetWorkbenchV1().Identity with { Version = 2, PicturesFrom = 2 };

    public override InputSchema Schema { get; } = FileCabinetWorkbenchInputs.SchemaV2();

    public override IReadOnlyList<string> StockIds { get; } = [CabinetPlywood, MdfStock, LaminateStock, StudStock, FootStock, TrimStock];

    public override IReadOnlyList<string> ToolIds { get; } = [Saw, Vac, Sawhorse];

    public override IReadOnlyList<PlanQuestion> Questions => FileCabinetWorkbenchContent.QuestionsV2;

    public override IReadOnlyList<CommonSize> CommonSizes { get; } =
    [
        .. new FileCabinetWorkbenchV1().CommonSizes.Zip(["One box", "One box", "One long box", "And a miter saw"],
            (size, label) => size with { Name = size.Name.Replace(" and a saw", "", StringComparison.Ordinal), Label = label }),
    ];

    public bool FewestSheets => true;

    public ShoppingText Shopping { get; } = ShoppingText.Default with
    {
        Uses = new Dictionary<string, string>
        {
            [FileCabinetWorkbenchPictureSteps.FrameScrew] = "Base frame and feet",
            [FileCabinetWorkbenchPictureSteps.PocketScrew] = "Box and MDF top",
            [FileCabinetWorkbenchPictureSteps.LongScrew] = "Box to base, and the saw shelf if you build one",
            [FileCabinetWorkbenchPictureSteps.Brad] = "Trim",
            [FileCabinetWorkbenchPictureSteps.Glue] = "One bottle does the whole build",
            [FileCabinetWorkbenchPictureSteps.Cement] = "Laminate",
            [FileCabinetWorkbenchPictureSteps.SawBolt] = "Saw to its shelf",
        },
    };

    public override IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        var g = new FileCabinetWorkbenchGeometryV2(inputs, reference);
        if (g.BaseTop is >= LowestBase and <= HighestBase)
            return Check(g, reference);

        string Inches(decimal inches) => InchFormatter.Format(inches);
        var (lowest, highest) = (g.HeightFor(LowestBase), Math.Min(42, g.HeightFor(HighestBase)));
        return
        [
            new()
            {
                Severity = ValidationSeverity.Error, Code = FileCabinetWorkbenchCodes.CounterHeight, InputKey = Keys.CounterHeight,
                Message = $"With cabinets {Inches(g.CabinetHeight)} tall, the counter can be {Inches(lowest)} to {Inches(highest)} high.",
            },
        ];
    }

    public override PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        var g = new FileCabinetWorkbenchGeometryV2(inputs, reference);
        var parts = FileCabinetWorkbenchGenerator.ShareNumbersOfIdenticalParts(
            [.. FileCabinetWorkbenchGenerator.CutParts(g).Select(p => p.Stock == LaminateStock ? p with { SheetBlank = Oversize(g, p) } : p)]);
        FileCabinetWorkbenchGenerator.AddCabinets(parts, g);
        if (g.Saw)
            parts.AddRange(StationTools(g, reference));

        var (steps, ordered, hardware) = FileCabinetWorkbenchPictureSteps.Build(g, reference, parts);
        return new PlanResult
        {
            Parts = ordered,
            Slides = [new Slide(FileCabinetWorkbenchGenerator.DrawerSlide, Axis.Z, 0.62m * g.CabinetDepth)],
            Steps = steps,
            Hardware = hardware,
            Glance = FileCabinetWorkbenchContent.Glance,
            Assembly = FileCabinetWorkbenchContent.Assembly(ordered, sidesOnBottom: true),
            Summary = FileCabinetWorkbenchGenerator.Summary(g, counter: true),
            Top = g.Saw ? g.CounterHeight : null,
        };
    }

    /// <summary>
    /// Laminate is cut 1/2" over its top both ways and trimmed flush; a half is only over at its outer end, and nothing is
    /// longer than its sheet.
    /// </summary>
    private static SheetBlank Oversize(FileCabinetWorkbenchGeometryV2 g, Part laminate)
    {
        var half = g.Split && laminate.Id != "station-laminate";
        return new(laminate.Id, laminate.Width + 0.5m, Math.Min(g.Laminate.LengthsAvailable.Max(), laminate.Length + (half ? 0.25m : 0.5m)));
    }

    private static IEnumerable<Part> StationTools(FileCabinetWorkbenchGeometryV2 g, ReferenceValues reference)
    {
        const decimal back = 0.1m;   // a hair off the wall
        var center = g.TrimThickness + g.BoxWidth + g.StationWidth / 2;
        var (saw, vac) = (reference.Tools[Saw], reference.Tools[Vac]);
        // Its table lands level with the counters whatever the drop, so its feet can sit a little into the shelf.
        yield return ToolPart.Place(reference, Saw, new(center - saw.Footprint.Width / 2, g.CounterHeight - saw.Points["table"].Y, back),
            "saw-tool", "M-01", "Miter saw", AssembleStyle.Drop, step: 0, group: "saw", explode: new(0, 26, 0));
        yield return ToolPart.Place(reference, Vac, new(center - vac.Footprint.Width / 2, 0, back),
            "vac-tool", "V-01", "Shop vac", AssembleStyle.SlideIn, step: 0, group: "vac", explode: new(0, 0, 30));
    }
}

/// <summary>
/// Version 2's box: the sides stand on a bottom as wide as the top (FC-D59). Plywood counts as 3/4", its sold size, so
/// every cut and mark lands on an eighth and each bay is a hair roomier; a 24" deep box is half a 48" sheet.
/// </summary>
internal sealed class FileCabinetWorkbenchGeometryV2(NormalizedInputs inputs, ReferenceValues reference) : FileCabinetWorkbenchGeometry(
    inputs, reference, FileCabinetWorkbenchV2.CabinetPlywood,
    inputs.GetNumber(Keys.CounterHeight)!.Value - inputs.GetNumber(Keys.CabinetHeight)!.Value - BoxAndTop)
{
    /// <summary>What the box and its top add to a cabinet's height.</summary>
    private const decimal BoxAndTop = 2.5m;

    protected override decimal Counted => 0.75m;
    public override decimal BoxDepth => Math.Max(CabinetDepth, 24m);
    public override decimal StripLength => Math.Ceiling((CabinetHeight + HeadRoom) * 8) / 8;
    public override decimal SideHeight => P + StripLength;
    public override decimal SideStart => P;
    public override decimal BottomInset => 0m;
    public override decimal ShelfBottom => BaseTop + CleatLine;
    public override decimal LeftHalf => Math.Ceiling(TopLength * 4) / 8;

    /// <summary>The line the cleats go under, up from the underside of the box.</summary>
    public decimal CleatLine => Math.Floor((SideHeight + P - SawDrop) * 8) / 8;

    public decimal HeightFor(decimal baseTop) => baseTop + CabinetHeight + BoxAndTop;
}
