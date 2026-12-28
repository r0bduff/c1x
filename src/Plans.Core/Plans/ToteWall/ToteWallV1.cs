using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Rules;
using Plans.Core.Shopping;
using Plans.Core.Units;
using Keys = Plans.Core.Plans.ToteWall.ToteWallInputs.Keys;

namespace Plans.Core.Plans.ToteWall;

/// <summary>The tote wall's own validation codes. Stable once released, like the shared ones (<see cref="RuleCodes"/>).</summary>
public static class ToteWallCodes
{
    /// <summary>A custom tote whose lip is not below its overall height. An error (TW-D14 rule 1).</summary>
    public const string ToteLipInvalid = "TOTE_LIP_INVALID";

    /// <summary>
    /// A custom tote whose lip would rest on each rail by less than the minimum, because the rim
    /// sticks out too little past the body. An error (TW-D14 rule 1b, TW-D29).
    /// </summary>
    public const string ToteRimTooNarrow = "TOTE_RIM_TOO_NARROW";

    /// <summary>The rack is wider than the longest board the stringers come in. An error (TW-D14 rule 2).</summary>
    public const string StringerTooLong = "STRINGER_TOO_LONG";

    /// <summary>The totes slide out: the rim clears the uprights (TW-D6, TW-D29). Always a pass for a buildable rack (CR-07).</summary>
    public const string TotesSlideOut = "TOTES_SLIDE_OUT";

    /// <summary>Room to lift a lid between rows. Always a pass today: the gap can't go below ½" (CR-07).</summary>
    public const string LidRoom = "LID_ROOM";
}

/// <summary>
/// <c>tote-wall@1</c>: a free-standing 2x4 rack for 27-gallon totes that slide in on ripped
/// rails (EP-Tote-Wall). ST-01 gave it its identity, inputs and safety checks; ST-02 builds its
/// parts, hardware, steps and summary (see <see cref="ToteWallGenerator"/>).
/// </summary>
public class ToteWallV1 : IPlanGenerator
{
    public const string Id = "tote-wall";

    /// <summary>The kiln-dried 2x4 stock: stringers, uprights, rails and braces.</summary>
    public const string StudStock = "2x4";

    /// <summary>The pressure-treated 2x4 stock, used for the bottom stringers when asked for.</summary>
    public const string TreatedStock = "2x4-treated";

    /// <summary>A top rail above this is awkward to lift totes down from (TW-D14 rule 4).</summary>
    public const decimal ReachLimit = 72m;

    /// <summary>Taller than this many times its depth, an unanchored rack can tip (TW-D14 rule 5).</summary>
    public const decimal MaxTipRatio = 3m;

    public virtual PlanIdentity Identity { get; } = new()
    {
        DefaultView = new(0.6m, 0.35m, 1m),
        Id = Id, Version = 1, Name = "Tote storage wall", Status = PlanStatus.Live,
        Access = PlanAccess.Free, Build = PlanBuild.BuiltAndTested, Category = "Storage", Position = 1,
        Summary = "Wall shelving for 27-gallon storage totes that pull out on rails, built for your wall and ceiling.",
        Area = PlanArea.GarageAndHome, Skill = PlanSkill.Beginner, Time = "One weekend",
    };

    public string ShortName => "tote wall";
    public IReadOnlyList<PlanTool> Tools => ToteWallContent.Tools;
    public IReadOnlyList<FinishingNote> Finishing => ToteWallContent.Finishing;
    public IReadOnlyList<PlanQuestion> Questions => ToteWallContent.Questions;

    public InputSchema Schema { get; } = ToteWallInputs.Schema();

    public IReadOnlyList<string> StockIds { get; } = [StudStock, TreatedStock];

    /// <summary>CR-25: the totes are held, not bought, and what each board and screw is for.</summary>
    public ShoppingText Shopping { get; } = new("Totes", "Skip if you have totes", new Dictionary<string, string>
    {
        [StudStock] = "Uprights, rails and braces",
        [TreatedStock] = "Bottom stringers",
        ["screw-3in"] = "Frames and braces",
        ["screw-2-5in"] = "Rails",
        ["wall-screw"] = "Fixing to the wall studs",
    });

    /// <summary>The front drawing: totes shown, rail tops written down the side (ST-06, DR-D4).</summary>
    public IReadOnlyList<PlanView> Views { get; } =
    [
        new PlanView
        {
            Id = "front", Title = "Front elevation", Direction = ViewDirection.Front, ShowReference = true,
            HeightMarks = new ViewHeightMarks("railHeights", "Rail top"),
        },
    ];

    /// <summary>
    /// The builder's letters (CR-10), in the order the parts are first cut: upright A, rail B, stringer C,
    /// treated stringer D, then one letter per brace length. Totes (<c>B-01</c>) carry none.
    /// </summary>
    public IReadOnlyDictionary<string, string> PartLetters { get; } = new Dictionary<string, string>
    {
        ["U-01"] = "A", ["R-01"] = "B", ["R-02"] = "B", ["S-01"] = "C", ["S-02"] = "D",
        // At most one brace length per bay (TW-D24), so as many brace numbers as the 8-bay limit.
        ["X-01"] = Results.PartLetters.At(4), ["X-02"] = Results.PartLetters.At(5),
        ["X-03"] = Results.PartLetters.At(6), ["X-04"] = Results.PartLetters.At(7),
        ["X-05"] = Results.PartLetters.At(8), ["X-06"] = Results.PartLetters.At(9),
        ["X-07"] = Results.PartLetters.At(10), ["X-08"] = Results.PartLetters.At(11),
    };

    /// <summary>A ripped rail and a whole-board rail are never in one build (ripping is an option), so they share B.</summary>
    public IReadOnlyList<ExclusivePartPair> ExclusivePartNumbers { get; } = [new("R-01", "R-02")];

    /// <summary>
    /// The four example builds (TW-D30), each the inputs of a confirmed golden case: TW-GC-01, TW-GC-03,
    /// TW-GC-17 and TW-GC-13 (EP-Tote-Wall/ST-05).
    /// </summary>
    public IReadOnlyList<ShowcasePreset> Showcase { get; } =
    [
        Preset("Default", (Keys.Bays, "4"), (Keys.Rows, "5"), (Keys.Gap, "1.5"), (Keys.Tote, "greenmade-27")),
        Preset("Three by four", (Keys.Bays, "3"), (Keys.Rows, "4"), (Keys.Gap, "1"), (Keys.Tote, "greenmade-27")),
        Preset("Five wide", (Keys.Bays, "5"), (Keys.Rows, "5"), (Keys.Gap, "1.5"), (Keys.Tote, "greenmade-27")),
        Preset("On the wall", (Keys.Bays, "4"), (Keys.Rows, "5"), (Keys.Gap, "1.5"), (Keys.Tote, "greenmade-27"), (Keys.Mounting, ToteWallInputs.MountingOptions.Wall)),
    ];

    /// <summary>The sizes a visitor starts from on the plan page (CR-26); each label's tote count is bays x rows.</summary>
    public IReadOnlyList<CommonSize> CommonSizes { get; } =
    [
        Size("Closet", 3, 4),
        Size("Default", 4, 5),
        Size("Garage", 5, 4),
        Size("Basement", 5, 5),
    ];

    /// <summary>
    /// The checks, in the order TW-D14 lists them, returning every message that applies. A custom
    /// tote with a bad lip height or a rim too narrow to hang on the rails stops there: the sizes
    /// after it would mean nothing.
    /// </summary>
    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        var messages = new List<ValidationMessage>();

        // Only a custom tote can fail the tote checks (a catalog tote is verified). Both run, and
        // if either fires the sizes after them would mean nothing, so the other checks are skipped.
        if (inputs.GetCatalogRef(Keys.Tote) == CatalogRefInput.Custom)
        {
            var tote = ToteWallGeometry.ResolveTote(inputs, reference);
            if (tote.LipHeight >= tote.HeightWithLid)
                messages.Add(ToteLipInvalid(tote));

            var thickness = reference.GetStock(StudStock).ActualThickness;
            var overlap = ToteWallGeometry.LipOverlapFor(tote, thickness);
            if (overlap < ToteWallGeometry.MinLipOverlap)
                messages.Add(ToteRimTooNarrow(tote, overlap));

            if (messages.Count > 0)
                return messages;
        }

        var geometry = ToteWallGeometry.From(inputs, reference);

        if (geometry.OverallWidth > geometry.LongestStringerBoard)
            messages.Add(StringerTooLong(geometry));

        // The six checks, in the order of the plan page's panel (CR-07, CR-08). The height and width
        // limits are warnings shown as fails, so they never block. Screwed to the wall the rack is anchored, so only
        // free-standing racks can tip.
        messages.Add(TotesSlideOut(geometry));
        messages.Add(LidRoom(geometry));
        var reach = SharedRules.CheckReach(geometry.TopRailTop, ReachLimit, "Top row", Keys.Rows);
        // Version 2 says it Robert's way (2026-12-26, TW-D40); version 1's words are locked.
        messages.Add(Identity.Version >= 2 && reach.Severity == ValidationSeverity.Warning
            ? reach with { Title = $"You'll need a step stool for this layout to access any totes above {InchFormatter.Format(ReachLimit)}", Detail = "" }
            : reach);
        messages.Add(SharedRules.CheckTipOver(
            geometry.OverallHeight, geometry.FrameDepth, MaxTipRatio, isAnchored: !geometry.FreeStanding, Keys.Rows));
        messages.Add(SharedRules.CheckSizeLimit(
            geometry.OverallHeight, inputs.GetNumber(Keys.CeilingHeight), Axis.Y, "Max height", Keys.CeilingHeight,
            () => DropRows(geometry, inputs.GetNumber(Keys.CeilingHeight)!.Value)));
        messages.Add(SharedRules.CheckSizeLimit(
            geometry.OverallWidth, inputs.GetNumber(Keys.MaxWidth), Axis.X, "Max width", Keys.MaxWidth,
            () => DropWidth(geometry, inputs.GetNumber(Keys.MaxWidth)!.Value)));

        return messages;
    }

    /// <summary>The parts, hardware, steps and summary for inputs that passed <see cref="Validate"/> (EP-Tote-Wall/ST-02).</summary>
    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);
        return ToteWallGenerator.Build(inputs, reference, PartLetters, Identity.Version);
    }

    private static CommonSize Size(string name, int bays, int rows) => new()
    {
        Name = name, Label = $"{bays} x {rows}, {bays * rows} totes",
        Inputs = new Dictionary<string, string> { [Keys.Bays] = $"{bays}", [Keys.Rows] = $"{rows}" },
    };

    /// <summary>CR-26 Req 4: the most rows, fewer than now, that get the rack under the ceiling; none if even the fewest don't.</summary>
    private static CheckFix? DropRows(ToteWallGeometry g, decimal ceiling)
    {
        var perRow = g.Tote.HeightWithLid + g.Gap;
        for (var rows = g.Rows - 1; rows >= ToteWallInputs.Rows.Min; rows--)
            if (g.OverallHeight - (g.Rows - rows) * perRow < ceiling)
                return new CheckFix(
                    $"Drop to {Counted(rows, "row")} to clear your {InchFormatter.Format(ceiling)} ceiling.",
                    g.Rows - rows == 1 ? "Drop a row" : $"Drop {g.Rows - rows} rows",
                    new Dictionary<string, string> { [Keys.Rows] = $"{rows}" });

        return null;
    }

    /// <summary>CR-26 Req 4: the most bays, fewer than now, that get the rack under the max width and still fit the stringer board (so the fix never blocks the build).</summary>
    private static CheckFix? DropWidth(ToteWallGeometry g, decimal maxWidth)
    {
        for (var bays = g.Bays - 1; bays >= ToteWallInputs.Bays.Min; bays--)
            if (WidthFor(g, bays) < maxWidth && WidthFor(g, bays) <= g.LongestStringerBoard)
                return BaysFix(g, bays, $"to fit your {InchFormatter.Format(maxWidth)} space");

        return null;
    }

    /// <summary>CR-26 Req 4: the most bays that fit the longest stringer board; none if even one doesn't.</summary>
    private static CheckFix? DropToFitBoard(ToteWallGeometry g)
    {
        for (var bays = g.Bays - 1; bays >= ToteWallInputs.Bays.Min; bays--)
            if (WidthFor(g, bays) <= g.LongestStringerBoard)
                return BaysFix(g, bays, "so the stringers fit the longest board");

        return null;
    }

    private static CheckFix BaysFix(ToteWallGeometry g, int bays, string reason) => new(
        $"Drop to {Counted(bays, "bay")} {reason}.",
        g.Bays - bays == 1 ? "Drop a bay" : $"Drop {g.Bays - bays} bays",
        new Dictionary<string, string> { [Keys.Bays] = $"{bays}" });

    /// <summary>TW-D10: (bays + 1) uprights and one bay opening per bay.</summary>
    private static decimal WidthFor(ToteWallGeometry g, int bays) => (bays + 1) * g.Thickness + bays * g.BayOpening;

    private static string Counted(int n, string noun) => n == 1 ? $"1 {noun}" : $"{n} {noun}s";

    private static ShowcasePreset Preset(string name, params (string Key, string Value)[] inputs) =>
        new() { Name = name, Inputs = inputs.ToDictionary(i => i.Key, i => i.Value) };

    /// <summary>The space left between the rim and each upright (TW-D6: at least ⅜"), so a buildable rack always passes.</summary>
    private static ValidationMessage TotesSlideOut(ToteWallGeometry g)
    {
        var space = g.RimToUpright;
        var detail = $"{InchFormatter.Format(space)} from rim to upright each side";
        return new()
        {
            Severity = ValidationSeverity.Pass,
            Code = ToteWallCodes.TotesSlideOut,
            InputKey = Keys.Tote,
            Title = "Totes slide out",
            Detail = detail,
            Message = $"The totes slide out freely: {detail}.",
            Values = new Dictionary<string, decimal> { ["rimToUpright"] = space },
        };
    }

    private static ValidationMessage LidRoom(ToteWallGeometry g)
    {
        var detail = $"{InchFormatter.Format(g.Gap)} gap between rows";
        return new()
        {
            Severity = ValidationSeverity.Pass,
            Code = ToteWallCodes.LidRoom,
            InputKey = Keys.Gap,
            Title = "Room to lift lids",
            Detail = detail,
            Message = $"There is room to lift the lids: {detail}.",
            Values = new Dictionary<string, decimal> { ["gap"] = g.Gap },
        };
    }

    private static ValidationMessage ToteLipInvalid(ToteSpec tote) => new()
    {
        Severity = ValidationSeverity.Error,
        Code = ToteWallCodes.ToteLipInvalid,
        InputKey = Keys.CustomLipHeight,
        Message = $"The lip ({InchFormatter.Format(tote.LipHeight)} up from the bottom) has to be below " +
                  $"the tote's full height ({InchFormatter.Format(tote.HeightWithLid)}). Check your measurements.",
        Values = new Dictionary<string, decimal>
        {
            ["lipHeight"] = tote.LipHeight,
            ["heightWithLid"] = tote.HeightWithLid,
        },
    };

    private static ValidationMessage ToteRimTooNarrow(ToteSpec tote, decimal lipOverlap) => new()
    {
        Severity = ValidationSeverity.Error,
        Code = ToteWallCodes.ToteRimTooNarrow,
        InputKey = Keys.CustomRimOverhang,
        Message = "This tote's rim is too narrow to hang safely on the rails.",
        Values = new Dictionary<string, decimal>
        {
            ["rimOverhang"] = tote.RimThickness,
            ["lipOverlap"] = lipOverlap,
            ["minLipOverlap"] = ToteWallGeometry.MinLipOverlap,
        },
    };

    private static ValidationMessage StringerTooLong(ToteWallGeometry geometry) => new()
    {
        Severity = ValidationSeverity.Error,
        Code = ToteWallCodes.StringerTooLong,
        InputKey = Keys.Bays,
        Message = $"The rack would be {InchFormatter.Format(geometry.OverallWidth)} wide, wider than the longest " +
                  $"board ({InchFormatter.Format(geometry.LongestStringerBoard, LengthStyle.Size)}), so build two racks side by side.",
        Fix = DropToFitBoard(geometry),
        Values = new Dictionary<string, decimal>
        {
            ["overallWidth"] = geometry.OverallWidth,
            ["longestBoard"] = geometry.LongestStringerBoard,
        },
    };
}
