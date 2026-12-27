using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Rules;
using Plans.Core.Shopping;
using Plans.Core.Units;
using Keys = Plans.Core.Plans.PowerWall.PowerWallInputs.Keys;

namespace Plans.Core.Plans.PowerWall;

/// <summary>The power wall's own validation codes. Stable once released.</summary>
public static class PowerWallCodes
{
    public const string PanelTooLong = "PANEL_TOO_LONG";
    public const string ChargerRoomTight = "CHARGER_ROOM_TIGHT";
    public const string ChargersReduced = "CHARGERS_REDUCED";
}

/// <summary>
/// <c>drill-battery-wall@2</c>, the power tool shelf (EP-Power-Wall, PW-D53 to PW-D57): a plywood rack hung on a French
/// cleat, with tools in slots and chargers on a shelf that tilts toward you. Every cut lands on an eighth, the last slot of a
/// rack for 4 tools or more is wider and holds a jigsaw, wood screws go into the studs, one stud is a warning, the tools
/// are finished models and each step describes its picture. Version 1 was removed before it was ever sold (PW-D58).
/// </summary>
public sealed class PowerWallV2 : IPlanGenerator
{
    public const string Id = "drill-battery-wall";

    public const string CabinetPlywood = "cabinet-plywood-3-4";
    public const string LipStock = "1x2";

    public PlanIdentity Identity { get; } = new()
    {
        DefaultView = new(0.55m, 0.32m, 1m),
        Id = Id, Version = 2, PicturesFrom = 2, Name = "Power tool shelf", Status = PlanStatus.Live,
        Access = PlanAccess.Paid, PriceCents = 1000, Build = PlanBuild.FirstBuild, Category = "Storage", Position = 2,
        Summary = "Tools hang through slots in the bottom, with chargers and spare packs on a shelf that tilts toward you.",
        Area = PlanArea.GarageAndHome, Skill = PlanSkill.BeginnerPlus, Time = "One day", WallHung = true,

        // The buy panel (EP-Plan-Engine/CR-33 Req 9). Draft wording.
        Includes =
        [
            new(PlanIncludeCount.Parts, "parts to cut, lettered to the 3D model"),
            new(PlanIncludeCount.Steps, "build steps, in order"),
        ],
        Caution = new("Check first",
        [
            "The wall cleat must screw into wood studs. Most racks reach two or more.",
            "Every tool handle must be 1 1/4 in wide or less, and every battery foot 2 1/2 in or more.",
            "Leave about 13 in of clear wall below the rack for the hanging tools.",
        ]),
    };

    public InputSchema Schema { get; } = PowerWallInputs.Schema();

    public IReadOnlyList<string> StockIds { get; } = [CabinetPlywood, LipStock];

    public IReadOnlyList<string> ToolIds { get; } = [.. PowerWallGear.ToolIds, .. PowerWallPictureSteps.ToolIds];

    /// <summary>PW-D45.</summary>
    public bool CrosscutSheetsFirst => true;

    /// <summary>PW-D42: the order the parts are first cut, skipping I and O.</summary>
    internal static readonly IReadOnlyDictionary<string, string> Letters = new Dictionary<string, string>
    {
        ["BT-01"] = "A", ["SH-01"] = "B", ["BK-01"] = "C", ["SD-01"] = "D", ["SD-02"] = "E",
        ["CS-01"] = "F", ["CL-01"] = "G", ["SP-01"] = "H", ["LP-01"] = "J",
    };

    public IReadOnlyDictionary<string, string> PartLetters => Letters;

    public string ShortName => "tool shelf";

    public IReadOnlyList<PlanTool> Tools => PowerWallContent.Tools;
    public IReadOnlyList<FinishingNote> Finishing => PowerWallContent.Finishing;
    public IReadOnlyList<PlanQuestion> Questions => PowerWallContent.Questions;

    /// <summary>The showcase builds are golden cases PW-GC-02, PW-GC-01 (the default) and PW-GC-03.</summary>
    public IReadOnlyList<ShowcasePreset> Showcase { get; } =
    [
        Preset("4 tools", "4", "10", "1"),
        Preset("6 tools", "6", "10", "2"),
        Preset("8 tools", "8", "10.5", "3"),
    ];

    /// <summary>CR-02: each sets only the tools and chargers, so the builder's other settings stay.</summary>
    public IReadOnlyList<CommonSize> CommonSizes { get; } =
    [
        Size("4 tools", "1 charger", "4", "1"),
        Size("6 tools", "2 chargers", "6", "2"),
        Size("8 tools", "3 chargers", "8", "3"),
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

    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        var g = new PowerWallGeometry(inputs, reference);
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

    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        var g = new PowerWallGeometry(inputs, reference);
        List<Part> cut = PowerWallGenerator.CutParts(g);
        var (steps, parts, hardware) = PowerWallPictureSteps.Build(g, reference, [.. cut, .. PowerWallGear.Parts(g, reference)]);
        return new PlanResult
        {
            Parts = parts,
            Steps = steps,
            Hardware = hardware,
            Summary = PowerWallGenerator.Summary(g, cut),
            Glance = PowerWallContent.Glance(steps.First(step => step.People > 1).Number),
            Assembly = PowerWallContent.Assembly,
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

    private static ValidationMessage Check(
        bool failed, ValidationSeverity severity, string code, string key,
        (string Title, string Message) bad, (string Title, string Message) good) => new()
    {
        Severity = failed ? severity : ValidationSeverity.Pass,
        Code = code,
        InputKey = key,
        Title = (failed ? bad : good).Title,
        Message = (failed ? bad : good).Message,
    };

    private static CommonSize Size(string name, string label, string slots, string chargers) => new()
    {
        Name = name,
        Label = label,
        Inputs = new Dictionary<string, string> { [Keys.Slots] = slots, [Keys.Chargers] = chargers },
    };

    private static ShowcasePreset Preset(string name, string slots, string depth, string chargers) => new()
    {
        Name = name,
        Inputs = new Dictionary<string, string>
        {
            [Keys.Slots] = slots, [Keys.SlotPitch] = "4.5", [Keys.Depth] = depth, [Keys.ToolHeight] = "6",
            [Keys.ChargerGap] = "6.5", [Keys.Chargers] = chargers,
        },
    };
}
