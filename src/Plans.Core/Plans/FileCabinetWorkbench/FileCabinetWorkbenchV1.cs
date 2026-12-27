using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Keys = Plans.Core.Plans.FileCabinetWorkbench.FileCabinetWorkbenchInputs.Keys;

namespace Plans.Core.Plans.FileCabinetWorkbench;

/// <summary>The workbench's own validation codes. Stable once released.</summary>
public static class FileCabinetWorkbenchCodes
{
    public const string SheetPartTooBig = "SHEET_PART_TOO_BIG";
    public const string BoardTooLong = "BOARD_TOO_LONG";
    public const string SawShelfTooLow = "SAW_SHELF_TOO_LOW";
    public const string CounterHeight = "COUNTER_HEIGHT";
}

/// <summary>
/// <c>file-cabinet-workbench@1</c>: a plywood box around the desk cabinets the builder owns, on a 2x4 base, with an
/// optional miter saw station between two boxes (EP-File-Cabinet-Workbench/ST-01, ST-02).
/// </summary>
public class FileCabinetWorkbenchV1 : IPlanGenerator
{
    public const string Id = "file-cabinet-workbench";

    public const string PlywoodStock = "birch-plywood-3-4";
    public const string MdfStock = "mdf-3-4";
    public const string LaminateStock = "laminate";
    public const string StudStock = "2x4";
    public const string FootStock = "4x4";
    public const string TrimStock = "1x2";
    internal const string SawTool = "miter-saw-12-slider";
    internal const string VacTool = "shop-vac-16gal";

    /// <summary>The base rails stop at 8 ft, though the shared 2x4 goes longer (FC-D54).</summary>
    private const decimal RailLimit = 96m;

    /// <summary>The plan's view, and every step's (FC-D24).</summary>
    internal static readonly Vec3 View = new(0.7m, 0.45m, 1m);

    /// <summary>FC-D15 letters by FC-D16 part number. U and V are the shorter right halves (FC-D54).</summary>
    internal static readonly IReadOnlyDictionary<string, string> Letters = new Dictionary<string, string>
    {
        ["S-01"] = "A", ["B-01"] = "B", ["T-01"] = "C", ["P-01"] = "D", ["L-01"] = "E", ["LA-01"] = "F",
        ["LA-02"] = "G", ["R-01"] = "H", ["X-01"] = "J", ["C-01"] = "K", ["F-01"] = "L", ["N-01"] = "M",
        ["N-02"] = "N", ["MD-01"] = "Q", ["N-03"] = "T", ["LA-03"] = "U", ["N-04"] = "V",
    };

    public virtual PlanIdentity Identity { get; } = new()
    {
        DefaultView = View,
        Id = Id, Version = 1, Name = "File cabinet workbench", Status = PlanStatus.Live,
        Access = PlanAccess.Paid, PriceCents = 1500, Build = PlanBuild.BuiltAndTested, Category = "Storage", Position = 3,
        Summary = "Old desk cabinets become a shop counter, with a miter saw station if you want one.",
        Area = PlanArea.Workshop, Skill = PlanSkill.BeginnerPlus, Time = "One to two weekends",

        // The buy panel (EP-Plan-Engine/CR-33 Req 9). Draft wording; the facts are FC-D5 and ST-01 Req 4.
        Includes =
        [
            new(PlanIncludeCount.Parts, "parts to cut, lettered to the 3D model"),
            new(PlanIncludeCount.Steps, "build steps, in order"),
        ],
        Caution = new("Check first",
        [
            "Have your cabinets first: the boxes are cut to fit them, and the plan doesn't build them.",
            "Measure every cabinet. If they differ, enter the largest width, depth and height.",
            "For the miter saw station, measure your saw from the bottom of its base to the top of its table.",
        ]),
    };

    public virtual InputSchema Schema { get; } = FileCabinetWorkbenchInputs.Schema();

    public virtual IReadOnlyList<string> StockIds { get; } = [PlywoodStock, MdfStock, LaminateStock, StudStock, FootStock, TrimStock];

    public virtual IReadOnlyList<string> ToolIds { get; } = [SawTool, VacTool];

    public IReadOnlyDictionary<string, string> PartLetters => Letters;

    public string ShortName => "workbench";

    public IReadOnlyList<PlanTool> Tools => FileCabinetWorkbenchContent.Tools;
    public IReadOnlyList<FinishingNote> Finishing => FileCabinetWorkbenchContent.Finishing;
    public virtual IReadOnlyList<PlanQuestion> Questions => FileCabinetWorkbenchContent.Questions;

    /// <summary>FC-D34: the showcase builds are golden cases FC-GC-02, FC-GC-10 and FC-GC-01.</summary>
    public IReadOnlyList<ShowcasePreset> Showcase { get; } =
    [
        Preset("3 cabinets", "3", FileCabinetWorkbenchInputs.LayoutOptions.OneUnit),
        Preset("6 cabinets", "6", FileCabinetWorkbenchInputs.LayoutOptions.OneUnit),
        Preset("Miter saw station", "3", FileCabinetWorkbenchInputs.LayoutOptions.TwoUnitsSaw,
            (Keys.StationWidth, "30"), (Keys.SawDrop, "3.75")),
    ];

    public virtual IReadOnlyList<CommonSize> CommonSizes { get; } =
    [
        Size("2 cabinets", "2", FileCabinetWorkbenchInputs.LayoutOptions.OneUnit),
        Size("3 cabinets", "3", FileCabinetWorkbenchInputs.LayoutOptions.OneUnit),
        Size("6 cabinets", "6", FileCabinetWorkbenchInputs.LayoutOptions.OneUnit),
        Size("6 cabinets and a saw", "3", FileCabinetWorkbenchInputs.LayoutOptions.TwoUnitsSaw),
    ];

    /// <summary>ST-01 Req 5: one message per code and input key, naming every part it covers.</summary>
    public virtual IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        return Check(new FileCabinetWorkbenchGeometry(inputs, reference), reference);
    }

    private protected static IReadOnlyList<ValidationMessage> Check(FileCabinetWorkbenchGeometry g, ReferenceValues reference)
    {
        var sheets = new List<(string Key, Part Part)>();
        var boards = new List<(string Key, Part Part)>();

        foreach (var part in FileCabinetWorkbenchGenerator.CutParts(g).OrderBy(p => Letters[p.PartNumber], StringComparer.Ordinal))
        {
            var stock = reference.GetStock(part.Stock);
            if (stock.Kind == StockKind.Sheet)
            {
                var length = stock.LengthsAvailable.Max();
                var (longSide, shortSide) = (Math.Max(stock.ActualWidth, length), Math.Min(stock.ActualWidth, length));
                if (part.Length <= longSide && part.Width <= shortSide)
                    continue;

                // The depth is at fault when the face's other side would fit a sheet. Strips have no depth side.
                var depth = part.PartNumber == "LA-01" || part.PartNumber == "LA-02" ? g.BoxDepth + g.TrimThickness : g.BoxDepth;
                var other = part.Length == depth ? part.Width : part.Length;
                var key = part.PartNumber != "P-01" && other <= longSide ? Keys.CabinetDepth
                    : part.PartNumber is "L-01" or "LA-02" ? Keys.StationWidth
                    : part.PartNumber is "S-01" or "P-01" ? Keys.CabinetHeight
                    : Keys.CabinetsPerUnit;
                sheets.Add((key, part));
            }
            else
            {
                var longest = stock.LengthsAvailable.Max();
                if (part.Length <= (part.PartNumber == "R-01" ? Math.Min(RailLimit, longest) : longest))
                    continue;

                var key = part.PartNumber switch
                {
                    "N-02" => Keys.StationWidth,
                    "X-01" or "C-01" or "N-03" => Keys.CabinetDepth,
                    _ => Keys.CabinetsPerUnit,
                };
                boards.Add((key, part));
            }
        }

        var messages = new List<ValidationMessage>();
        messages.AddRange(Errors(sheets, FileCabinetWorkbenchCodes.SheetPartTooBig, "too big to cut from one sheet"));
        messages.AddRange(Errors(boards, FileCabinetWorkbenchCodes.BoardTooLong, "too long to cut from one board"));

        if (g.Saw && SawShelfTooLow(g.ShelfBottom - g.RailHeight, g.BaseTop) is { } low)
            messages.Add(low);

        return messages;
    }

    /// <summary>
    /// The saw shelf's cleats can't hang below the box side. No input in range gets here (FC-D36); the guard stays.
    /// </summary>
    public static ValidationMessage? SawShelfTooLow(decimal cleatBottom, decimal sideBottom) =>
        cleatBottom >= sideBottom
            ? null
            : new()
            {
                Severity = ValidationSeverity.Error,
                Code = FileCabinetWorkbenchCodes.SawShelfTooLow,
                InputKey = Keys.SawDrop,
                Message = "The saw shelf would sit too low for its cleats to fit on the box sides. Check your saw drop.",
            };

    public virtual PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);
        return FileCabinetWorkbenchGenerator.Build(new FileCabinetWorkbenchGeometry(inputs, reference), reference);
    }

    private static IEnumerable<ValidationMessage> Errors(List<(string Key, Part Part)> failed, string code, string why) =>
        failed.GroupBy(f => f.Key).Select(byKey =>
        {
            var names = byKey.Select(f => $"{f.Part.Name} ({Letters[f.Part.PartNumber]})").Distinct().ToList();
            var advice = byKey.Key switch
            {
                Keys.CabinetsPerUnit => "Use fewer or narrower cabinets per unit.",
                Keys.CabinetDepth => "Use a shallower cabinet depth.",
                Keys.CabinetHeight => "Use a lower cabinet height.",
                _ => "Use a narrower station.",
            };
            return new ValidationMessage
            {
                Severity = ValidationSeverity.Error,
                Code = code,
                InputKey = byKey.Key,
                Message = $"{string.Join(", ", names)}: {why}. {advice}",
            };
        });

    private static ShowcasePreset Preset(string name, string cabinets, string layout, params (string Key, string Value)[] station)
    {
        var inputs = new Dictionary<string, string>
        {
            [Keys.CabinetWidth] = "15", [Keys.CabinetDepth] = "19", [Keys.CabinetHeight] = "27.5",
            [Keys.CabinetsPerUnit] = cabinets, [Keys.Layout] = layout,
        };
        foreach (var (key, value) in station)
            inputs[key] = value;
        return new() { Name = name, Inputs = inputs };
    }

    private static CommonSize Size(string name, string cabinets, string layout) => new()
    {
        Name = name, Label = name,
        Inputs = new Dictionary<string, string> { [Keys.Layout] = layout, [Keys.CabinetsPerUnit] = cabinets },
    };
}
