using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Shopping;

namespace Plans.Core.Plans.ColdFrame;

/// <summary>The cold frame's own validation codes. Stable once released.</summary>
public static class ColdFrameCodes
{
    public const string SlopeTooLow = "SLOPE_TOO_LOW";
    public const string SlopeTooSteep = "SLOPE_TOO_STEEP";
}

/// <summary>
/// <c>cold-frame@1</c>: a cedar raised bed with a cold frame built on top, under hinged polycarbonate lids
/// (EP-Cold-Frame/ST-01).
/// </summary>
public sealed class ColdFrameV1 : IPlanGenerator
{
    public const string Id = "cold-frame";

    public const string BoardStock = "cedar-1x6";
    public const string SquareStock = "cedar-2x2";
    public const string BeamStock = "cedar-2x4";
    public const string SlatStock = "cedar-1x2";
    public const string Panel6Stock = "poly-corrugated-6ft";
    public const string Panel8Stock = "poly-corrugated-8ft";

    public static class Keys
    {
        public const string Lids = "lids";
        public const string Panel = "panel";
        public const string Rise = "rise";
    }

    private const decimal MinSlope = 7.1m;   // the panel maker's least pitch (FR-D13)
    private const decimal MaxSlope = 25m;

    /// <summary>The default view, used by every step without its own.</summary>
    internal static readonly Vec3 View = new(0.75m, 0.55m, 1m);

    public PlanIdentity Identity { get; } = new()
    {
        DefaultView = View,
        Id = Id, Version = 1, Name = "Cold frame raised bed", Status = PlanStatus.Live,
        Access = PlanAccess.Paid, PriceCents = 1000, Build = PlanBuild.FirstBuild, Category = "Garden", Position = 4,
        Summary = "A cedar raised bed with a cold frame on top, sized in whole boards and whole roof panels, with lids that prop open on warm days.",
        Area = PlanArea.GardenAndYard, Skill = PlanSkill.BeginnerPlus, Time = "One weekend",
    };

    public string ShortName => "cold frame";
    public IReadOnlyList<PlanTool> Tools => ColdFrameContent.Tools;
    public IReadOnlyList<FinishingNote> Finishing => ColdFrameContent.Finishing;
    public IReadOnlyList<PlanQuestion> Questions => ColdFrameContent.Questions;

    /// <summary>The hinges are called out on the shopping list (ST-02 Req 3).</summary>
    public ShoppingText Shopping { get; } =
        ShoppingText.Default with { Uses = new Dictionary<string, string> { ["strap-hinge"] = "The lid hinges" } };

    public InputSchema Schema { get; } = new(
    [
        new NumberInput
        {
            Key = Keys.Lids, Label = "Lids", Group = "Size", Order = 10,
            Help = "Each lid adds 4 ft of length: 4, 8 or 12 ft.",
            Unit = NumberUnit.Count, Min = 1, Max = 3, Step = 1, Default = 2,
        },
        new ChoiceInput
        {
            Key = Keys.Panel, Label = "Roof panels", Group = "Size", Order = 20,
            Help = "Each panel is cut in half to cover one lid. 8 ft panels make a deeper bed.",
            Options = [new("6", "6 ft panels"), new("8", "8 ft panels")],
            Default = "8",
        },
        new NumberInput
        {
            Key = Keys.Rise, Label = "Back height", Group = "Slope", Order = 30,
            Help = "Boards the back stands above the front. More boards make a steeper lid.",
            Unit = NumberUnit.Count, Min = 1, Max = 3, Step = 1, Default = 2,
        },
    ]);

    public IReadOnlyList<string> StockIds { get; } =
        [BoardStock, SquareStock, BeamStock, SlatStock, Panel6Stock, Panel8Stock];

    /// <summary>FR-D14: fixed for every size, so smaller builds have gaps.</summary>
    public IReadOnlyDictionary<string, string> PartLetters { get; } = new Dictionary<string, string>
    {
        ["P-01"] = "A", ["P-02"] = "B", ["P-03"] = "C", ["P-04"] = "D", ["F-01"] = "E", ["B-01"] = "F",
        ["S-01"] = "G", ["S-02"] = "H", ["S-03"] = "J", ["S-04"] = "K", ["W-01"] = "L", ["R-01"] = "M",
        ["L-01"] = "N", ["L-02"] = "P", ["L-03"] = "Q", ["G-01"] = "R", ["K-01"] = "S", ["K-02"] = "T",
    };

    /// <summary>FR-D21: golden cases FR-GC-01 to FR-GC-04.</summary>
    public IReadOnlyList<ShowcasePreset> Showcase { get; } =
    [
        Preset("8 ft, 2 lids, 8 ft panels", "2", "8", "2"),
        Preset("4 ft, 1 lid", "1", "8", "2"),
        Preset("8 ft, 6 ft panels, low back", "2", "6", "1"),
        Preset("12 ft, 3 lids, tall back", "3", "8", "3"),
    ];

    /// <summary>The sizes a visitor starts from on the plan page (CR-02); only the lids, so the rest is kept.</summary>
    public IReadOnlyList<CommonSize> CommonSizes { get; } =
    [
        Size("4 ft bed", "1 lid", "1"),
        Size("8 ft bed", "2 lids", "2"),
        Size("12 ft bed", "3 lids", "3"),
    ];

    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        var slope = new ColdFrameGeometry(inputs, reference).SlopeDegrees;
        if (slope < MinSlope)
            return [Error(ColdFrameCodes.SlopeTooLow,
                "The lids would be flatter than 7.1 degrees and hold water. Raise the back.")];
        if (slope > MaxSlope)
            return [Error(ColdFrameCodes.SlopeTooSteep,
                "The lids would be steeper than 25 degrees. Lower the back or use 8 ft panels.")];
        return [];

        static ValidationMessage Error(string code, string message) =>
            new() { Severity = ValidationSeverity.Error, Code = code, InputKey = Keys.Rise, Message = message };
    }

    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);
        return ColdFrameGenerator.Build(new ColdFrameGeometry(inputs, reference), PartLetters);
    }

    private static CommonSize Size(string name, string label, string lids) =>
        new() { Name = name, Label = label, Inputs = new Dictionary<string, string> { [Keys.Lids] = lids } };

    private static ShowcasePreset Preset(string name, string lids, string panel, string rise) => new()
    {
        Name = name,
        Inputs = new Dictionary<string, string> { [Keys.Lids] = lids, [Keys.Panel] = panel, [Keys.Rise] = rise },
    };
}
