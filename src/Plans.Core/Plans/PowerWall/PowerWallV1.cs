using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Rules;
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
/// <c>drill-battery-wall@1</c>: a plywood rack hung on a French cleat, with tools in slots and chargers on a shelf
/// that tilts toward you (EP-Power-Wall/ST-01).
/// </summary>
public class PowerWallV1 : IPlanGenerator
{
    public const string Id = "drill-battery-wall";

    public const string PlywoodStock = "plywood-3-4";
    public const string LipStock = "1x2";

    public virtual PlanIdentity Identity { get; } = new()
    {
        DefaultView = new(0.55m, 0.32m, 1m),
        Id = Id, Version = 1, Name = "Power tool and battery wall", Status = PlanStatus.Live,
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
            "The rack must screw into at least two wood studs, 16 or 24 in apart.",
            "Every tool handle must be 1 1/4 in wide or less, and every battery foot 2 1/2 in or more.",
            "Leave about 13 in of clear wall below the rack for the hanging tools.",
        ]),
    };

    public virtual InputSchema Schema { get; } = PowerWallInputs.Schema();

    public virtual IReadOnlyList<string> StockIds { get; } = [PlywoodStock, LipStock];

    /// <summary>PW-D45.</summary>
    public bool CrosscutSheetsFirst => true;

    /// <summary>PW-D42: the order the parts are first cut, skipping I and O.</summary>
    internal static readonly IReadOnlyDictionary<string, string> Letters = new Dictionary<string, string>
    {
        ["BT-01"] = "A", ["SH-01"] = "B", ["BK-01"] = "C", ["SD-01"] = "D", ["SD-02"] = "E",
        ["CS-01"] = "F", ["CL-01"] = "G", ["SP-01"] = "H", ["LP-01"] = "J",
    };

    public IReadOnlyDictionary<string, string> PartLetters => Letters;

    public virtual string ShortName => "tool wall";

    public virtual IReadOnlyList<PlanTool> Tools => PowerWallContent.Tools;
    public virtual IReadOnlyList<FinishingNote> Finishing => PowerWallContent.Finishing;
    public virtual IReadOnlyList<PlanQuestion> Questions => PowerWallContent.Questions;

    /// <summary>The showcase builds are golden cases PW-GC-02, PW-GC-01 (the default) and PW-GC-03.</summary>
    public virtual IReadOnlyList<ShowcasePreset> Showcase { get; } =
    [
        Preset("4 tools", "4", "10", "yellow", "1"),
        Preset("6 tools", "6", "10", "red", "2"),
        Preset("8 tools", "8", "10.5", "teal", "3"),
    ];

    /// <summary>CR-02: each sets only the tools and chargers, so the builder's other settings stay.</summary>
    public IReadOnlyList<CommonSize> CommonSizes { get; } =
    [
        Size("4 tools", "1 charger", "4", "1"),
        Size("6 tools", "2 chargers", "6", "2"),
        Size("8 tools", "3 chargers", "8", "3"),
    ];

    /// <summary>Every check, in PW-D40's order.</summary>
    public virtual IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        var g = new PowerWallGeometry(inputs, reference);
        var (width, sheet) = (InchFormatter.Format(g.Width), InchFormatter.Format(g.SheetLength));
        var room = InchFormatter.Format(g.RoomOverSeatedPack);
        var fewer = g.Chargers < g.ChargersAsked;

        return
        [
            Check(g.Width > g.SheetLength, ValidationSeverity.Error, PowerWallCodes.PanelTooLong, Keys.Slots,
                ("Too wide for a sheet", $"At {width} wide, the cleats are longer than a {sheet} plywood sheet. Use fewer tools or a narrower slot spacing."),
                ("Fits a sheet", $"Every panel fits a {sheet} plywood sheet.")),
            SharedRules.CheckStudsHit(g.Studs.Count) with { InputKey = WallInputs.FirstStudKey },
            WallInputs.CheckFreeWall(g.Width, inputs),
            Check(g.RoomOverSeatedPack < 1.5m, ValidationSeverity.Warning, PowerWallCodes.ChargerRoomTight, Keys.ChargerGap,
                ("Tight over the chargers", $"Only {room} is left over a charger with a pack seated. Raise the charger gap."),
                ("Room over the chargers", $"{room} is left over a charger with a pack seated.")),
            Check(fewer, ValidationSeverity.Warning, PowerWallCodes.ChargersReduced, Keys.Chargers,
                ("Fewer chargers fit", $"Only {g.Chargers} of {g.ChargersAsked} chargers fit. Add tools or widen the slot spacing."),
                ("Chargers fit", "Every charger fits on the shelf.")),
        ];
    }

    public virtual PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);
        return PowerWallGenerator.Build(
            new PowerWallGeometry(inputs, reference), inputs.GetChoice(WallInputs.StudSpacingKey)!);
    }

    protected static ValidationMessage Check(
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

    private static ShowcasePreset Preset(string name, string slots, string depth, string kit, string chargers) => new()
    {
        Name = name,
        Inputs = new Dictionary<string, string>
        {
            [Keys.Slots] = slots, [Keys.SlotPitch] = "4.5", [Keys.Depth] = depth, [Keys.ToolHeight] = "6",
            [Keys.ChargerGap] = "6.5", [Keys.Kit] = kit, [Keys.Chargers] = chargers,
        },
    };
}
