using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Rules;
using Plans.Core.Shopping;
using Plans.Core.Units;
using Keys = Plans.Core.Plans.PowerWall.PowerWallInputs.Keys;

namespace Plans.Core.Plans.PowerWall;

/// <summary>
/// <c>drill-battery-wall@2</c>, the power tool shelf (PW-D53 to PW-D57): every cut lands on an eighth, the last slot of a
/// rack for 4 tools or more is wider and holds a jigsaw, wood screws go into the studs, one stud is a warning, the tools
/// are finished models and each step describes its picture. Version 1 stays for builds saved on it.
/// </summary>
public sealed class PowerWallV2 : PowerWallV1, IPlanGenerator
{
    public const string CabinetPlywood = "cabinet-plywood-3-4";

    public override PlanIdentity Identity { get; } = new PowerWallV1().Identity with
    {
        Version = 2, PicturesFrom = 2, Name = "Power tool shelf",
        Caution = new("Check first",
        [
            "The wall cleat must screw into wood studs. Most racks reach two or more.",
            "Every tool handle must be 1 1/4 in wide or less, and every battery foot 2 1/2 in or more.",
            "Leave about 13 in of clear wall below the rack for the hanging tools.",
        ]),
    };

    public override InputSchema Schema { get; } = PowerWallInputs.SchemaV2();

    public override IReadOnlyList<string> StockIds { get; } = [CabinetPlywood, LipStock];

    public IReadOnlyList<string> ToolIds { get; } = [.. PowerWallGearV2.ToolIds, .. PowerWallPictureSteps.ToolIds];

    public override string ShortName => "tool shelf";

    public override IReadOnlyList<PlanTool> Tools => PowerWallContent.ToolsV2;
    public override IReadOnlyList<PlanQuestion> Questions => PowerWallContent.QuestionsV2;

    /// <summary>The same three sizes, without a battery kit to choose.</summary>
    public override IReadOnlyList<ShowcasePreset> Showcase { get; } =
    [
        .. new PowerWallV1().Showcase.Select(preset => preset with
        {
            Inputs = preset.Inputs.Where(input => input.Key != Keys.Kit).ToDictionary(input => input.Key, input => input.Value),
        }),
    ];

    public ShoppingText Shopping { get; } = ShoppingText.Default with
    {
        Uses = new Dictionary<string, string>
        {
            [PowerWallPictureSteps.Glue] = "One bottle does the whole build",
            [PowerWallPictureSteps.LongScrew] = "The box and the lip",
            [PowerWallPictureSteps.ShortScrew] = "Rack cleat and spacer",
            [PowerWallPictureSteps.WallScrew] = "Wall cleat to the studs",
        },
    };

    public override IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        var g = new PowerWallGeometryV2(inputs, reference);
        string Inches(decimal inches) => InchFormatter.Format(inches);
        var room = Inches(Math.Max(0, Math.Floor(g.RoomOverSeatedPack * 8) / 8));

        return
        [
            Check(g.CleatLength > g.SheetLength, ValidationSeverity.Error, PowerWallCodes.PanelTooLong, Keys.Slots,
                ("Too wide for a sheet", $"At {Inches(g.Width)} wide, the shelves are longer than a {Inches(g.SheetLength)} plywood sheet. Use fewer tools or give each one less space."),
                ("Fits a sheet", $"Every panel fits a {Inches(g.SheetLength)} plywood sheet.")),
            Studs(g.Studs.Count),
            WallInputs.CheckFreeWall(g.Width, inputs),
            Check(g.RoomOverSeatedPack < 1.5m, ValidationSeverity.Warning, PowerWallCodes.ChargerRoomTight, Keys.ChargerGap,
                ("Tight over the chargers", $"Only {room} is left over a charger with a large pack on it. Raise the room over the chargers."),
                ("Room over the chargers", $"{room} is left over a charger with a large pack on it.")),
            Check(g.Chargers < g.ChargersAsked, ValidationSeverity.Warning, PowerWallCodes.ChargersReduced, Keys.Chargers,
                ("Fewer chargers fit", $"Only {g.Chargers} of {g.ChargersAsked} chargers fit on this shelf. Add tools or give each one more space."),
                ("Chargers fit", "Every charger fits on the shelf.")),
        ];
    }

    public override PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        var g = new PowerWallGeometryV2(inputs, reference);
        List<Part> cut = PowerWallGenerator.CutParts(g);
        var (steps, parts, hardware) = PowerWallPictureSteps.Build(g, reference, [.. cut, .. PowerWallGearV2.Parts(g, reference)]);
        return new PlanResult
        {
            Parts = parts,
            Steps = steps,
            Hardware = hardware,
            Summary = PowerWallGenerator.Summary(g, cut),
            Glance = PowerWallContent.GlanceV2(steps.First(step => step.People > 1).Number),
            Assembly = PowerWallContent.AssemblyV2,
            Top = g.Top,
            Foot = PowerWallGeometry.BottomHeight,
        };
    }

    /// <summary>PW-D55: none is an error; one is Robert's own warning.</summary>
    private static ValidationMessage Studs(int count) => SharedRules.CheckStudsHit(count) with
    {
        InputKey = WallInputs.FirstStudKey,
        Severity = count switch { 0 => ValidationSeverity.Error, 1 => ValidationSeverity.Warning, _ => ValidationSeverity.Pass },
        Title = count switch { 0 => "No stud", 1 => "Only one stud", _ => "Crosses at least two studs" },
        Message = count switch
        {
            0 => "No stud lands behind a rack this wide. Add tools, or change the first stud under More options.",
            1 => "Only one stud lands behind a rack this wide. Ensure you have a strong mounting point for your French cleat with a shelf this small.",
            _ => $"This lands on {count} studs.",
        },
    };
}

/// <summary>
/// Version 2's numbers: plywood counts as 3/4", its sold size, so everything a builder measures lands on an eighth, and
/// the chargers and packs are as big as the models drawn (PW-D53).
/// </summary>
internal sealed class PowerWallGeometryV2(NormalizedInputs inputs, ReferenceValues reference)
    : PowerWallGeometry(inputs, reference, PowerWallV2.CabinetPlywood, cleatLeft: 0.75m)
{
    /// <summary>A jigsaw's body right under its battery is 2 3/8" wide; the other tools hang by a narrower neck.</summary>
    public const decimal WideSlot = 2.5m;

    /// <summary>What a charger and a loose pack take along the shelf, with the gap after each.</summary>
    public const decimal ChargerSpace = 5.875m + GearGap, PackSpace = 3m + GearGap;

    /// <summary>A large pack standing on a charger: how high its back corner is over the shelf's underside, and how far out.</summary>
    private const decimal SeatedPackHeight = 5.85m, SeatedPackBack = 3.3m;

    public override decimal T => 0.75m;
    protected override int Grid => 8;

    /// <summary>As long as the backer (PW-D53), so more sizes come out of one sheet.</summary>
    public override decimal CleatLength => InnerWidth;

    /// <summary>A rack that only reaches one stud hangs centered on it (PW-D55).</summary>
    public override IReadOnlyList<decimal> Studs => base.Studs.Count == 1 ? [Width / 2] : base.Studs;

    /// <summary>About 1 in 4, so both ends of its line are on eighths.</summary>
    public override decimal ShelfRun => ShelfDepth;
    public override decimal ShelfRise => Math.Round(ShelfDepth * 2, MidpointRounding.AwayFromZero) / 8;

    public bool Jigsaw => Slots > 3;
    public override decimal WidthOfSlot(int slot) => Jigsaw && slot == Slots - 1 ? WideSlot : SlotWidth;
    public IReadOnlyList<decimal> SlotCentres => [.. Enumerable.Range(0, Slots).Select(k => Pitch / 2 + k * Pitch)];

    public override int Chargers => Math.Min(ChargersAsked, Math.Max(1, (int)decimal.Floor((InnerWidth - GearGap) / ChargerSpace)));
    public override int SparePacks => Math.Max(0, (int)decimal.Floor((InnerWidth - GearGap - Chargers * ChargerSpace) / PackSpace));

    public override decimal RoomOverSeatedPack =>
        TopShelfUnderside - (ChargerShelfBackBottom + SeatedPackHeight * Cos - SeatedPackBack * Sin);
}
