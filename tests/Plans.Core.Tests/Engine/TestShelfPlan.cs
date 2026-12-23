using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using static Plans.Core.Results.PartDimension;

namespace Plans.Core.Tests.Engine;

/// <summary>
/// <c>test-shelf@1</c>: a test-only plan that exercises the whole contract (ST-05 Req 6) without
/// being a real plan. A bookshelf sized for totes: two sides (the left one with a cord hole),
/// <c>shelves</c> shelves spaced one tote height plus 1" apart, screws, two steps, a headline
/// width and a table of shelf heights. Warns over 36" wide, refuses over 44".
/// <c>paid</c> makes it a paid plan and <c>coming</c> an unreleased one (CR-20). Public so the API tests (ST-08) can register it too.
/// </summary>
public sealed class TestShelfPlan(
    int version = 1, bool paid = false, bool coming = false, int priceCents = 1000,
    PlanBuild build = PlanBuild.BuiltAndTested) : IPlanGenerator
{
    public const string Id = "test-shelf";
    public const string Stock = "1x12";
    public const decimal WarnAbove = 36m;
    public const decimal ErrorAbove = 44m;

    /// <summary>Space above a tote, so it slides in under the next shelf.</summary>
    public const decimal Clearance = 1m;

    public static readonly NumberInput Width = new()
    {
        Key = "width", Label = "Width", Group = "Size", Order = 10,
        Unit = NumberUnit.Inches, Min = 12, Max = 48, Step = 0.5m, Default = 30,
    };

    public static readonly NumberInput Shelves = new()
    {
        Key = "shelves", Label = "Shelves", Group = "Size", Order = 20,
        Unit = NumberUnit.Count, Min = 1, Max = 5, Step = 1, Default = 3,
    };

    public static readonly ChoiceInput Finish = new()
    {
        Key = "finish", Label = "Finish", Group = "Build", Order = 30,
        Options = [new("natural", "Natural"), new("painted", "Painted")], Default = "natural",
    };

    public static readonly CatalogRefInput Tote = new()
    {
        Key = "tote", Label = "Tote", Group = "Tote", Order = 40,
        Catalog = ReferenceCatalogs.Totes, AllowCustom = true, Default = "greenmade-27",
    };

    /// <summary>The <c>VisibleWhen</c> input: only while <c>tote=custom</c>.</summary>
    public static readonly NumberInput CustomToteHeight = new()
    {
        Key = "customToteHeight", Label = "Tote height with lid", Group = "Tote", Order = 41,
        VisibleWhen = new VisibleWhen("tote", CatalogRefInput.Custom),
        Unit = NumberUnit.Inches, Min = 6, Max = 24, Step = 0.25m, Default = 14.5m,
    };

    /// <summary>The optional number: empty means "not set".</summary>
    public static readonly NumberInput CeilingHeight = new()
    {
        Key = "ceilingHeight", Label = "Ceiling height", Group = "Room", Order = 50,
        Unit = NumberUnit.Inches, Min = 24, Max = 192, Step = 0.5m, Optional = true,
    };

    public PlanIdentity Identity { get; } = new()
    {
        Id = Id, Version = version, Name = "Test shelf", Status = coming ? PlanStatus.Coming : PlanStatus.Live,
        Access = paid ? PlanAccess.Paid : PlanAccess.Free, PriceCents = paid ? priceCents : null, Build = build,Category = "Test", Summary = "Test plan.", Position = 1,
        Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
    };

    public InputSchema Schema { get; } = new([Width, Shelves, Finish, Tote, CustomToteHeight, CeilingHeight]);

    public IReadOnlyList<string> StockIds { get; } = [Stock];

    /// <summary>None unless a showcase test (CR-10) supplies some.</summary>
    public IReadOnlyList<ShowcasePreset> Showcase { get; init; } = [];

    /// <summary>False unless a step-text test (CR-21) wants steps in three phases ("Cut", "Frames", "Rails") with words.</summary>
    public bool StepText { get; init; }

    /// <summary>False unless a layout test (CR-40) wants step 2 to lay the two sides flat on the floor.</summary>
    public bool StepLayout { get; init; }

    public Vec3? StepTwoView { get; init; }

    /// <summary>None unless a view test (CR-15) supplies some.</summary>
    public IReadOnlyList<PlanView> Views { get; init; } = [];

    /// <summary>None unless a letter test (CR-22) supplies some.</summary>
    public IReadOnlyDictionary<string, string> PartLetters { get; init; } = new Dictionary<string, string>();

    /// <summary>None unless a letter test (CR-22) supplies some.</summary>
    public IReadOnlyList<ExclusivePartPair> ExclusivePartNumbers { get; init; } = [];

    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference)
    {
        var width = inputs.GetNumber(Width.Key)!.Value;
        var messages = new List<ValidationMessage>();

        if (width > ErrorAbove)
            messages.Add(new()
            {
                Severity = ValidationSeverity.Error, Code = "SHELF_TOO_WIDE", InputKey = Width.Key,
                Message = $"A shelf wider than {ErrorAbove}\" will sag under totes.",
                Values = new Dictionary<string, decimal> { ["width"] = width, ["max"] = ErrorAbove },
            });
        else if (width > WarnAbove)
            messages.Add(new()
            {
                Severity = ValidationSeverity.Warning, Code = "SHELF_SAG", InputKey = Width.Key,
                Message = $"Shelves wider than {WarnAbove}\" may sag; consider a centre support.",
                Values = new Dictionary<string, decimal> { ["width"] = width, ["limit"] = WarnAbove },
            });

        if (inputs.GetNumber(CeilingHeight.Key) is { } ceiling && SideHeight(inputs, reference) > ceiling)
            messages.Add(new()
            {
                Severity = ValidationSeverity.Warning, Code = "TOO_TALL", InputKey = CeilingHeight.Key,
                Message = "The shelf is taller than the ceiling.",
                Values = new Dictionary<string, decimal> { ["height"] = SideHeight(inputs, reference), ["ceiling"] = ceiling },
            });

        return messages;
    }

    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
    {
        var board = reference.GetStock(Stock);
        var t = board.ActualThickness;
        var depth = board.ActualWidth;
        var width = inputs.GetNumber(Width.Key)!.Value;
        var shelves = inputs.GetCount(Shelves.Key);
        var spacing = Spacing(inputs, reference);
        var height = SideHeight(inputs, reference);

        var upright = new Orientation(Thickness, Length, Width2);   // thickness along X; face u = Y, v = Z
        var flat = new Orientation(Length, Thickness, Width2);      // shelf lying flat

        Part Side(string id, string number, decimal x, IReadOnlyList<Cut> cuts) => new()
        {
            Id = id, PartNumber = number, Name = "Side", Role = PartRole.Cut, Stock = Stock,
            Length = height, Width = depth, Thickness = t, Min = new Vec3(x, 0, 0), Orientation = upright,
            Cuts = cuts, Appearance = Appearance.Lumber, Assemble = AssembleStyle.Grow, Step = 1,
        };

        var parts = new List<Part>
        {
            Side("side-left", "S-01", 0, [new Hole(2m, depth / 2, 1m)]),   // cord hole near the floor
            Side("side-right", "S-02", width - t, []),
        };
        for (var i = 0; i < shelves; i++)
            parts.Add(new()
            {
                Id = $"shelf-{i + 1}", PartNumber = "H-01", Name = "Shelf", Role = PartRole.Cut, Stock = Stock,
                Length = width - 2 * t, Width = depth, Thickness = t, Min = new Vec3(t, i * spacing, 0),
                Orientation = flat, Appearance = Appearance.Lumber, Assemble = AssembleStyle.Drop, Step = 2,
            });

        var finish = Finish.Options.First(o => o.Value == inputs.GetChoice(Finish.Key)).Label;

        var steps = new List<AssemblyStep>
        {
            new AssemblyStep { Number = 1, TitleKey = "cut-sides", Title = "Cut the sides and drill the cord hole", PartNumbers = ["S-01", "S-02"] },
            new AssemblyStep { Number = 2, TitleKey = "fit-shelves", Title = $"Fit the shelves ({finish})", View = StepTwoView, PartNumbers = ["H-01"], HardwareCodes = ["SCR-158"] },
        };
        if (StepText)
        {
            steps =
            [
                steps[0] with
                {
                    Phase = "Cut", Caption = "Cut both sides to the same length. Drill the cord hole in the left one.",
                    Check = "Stand the sides together: the tops should line up.", People = 1, WorksOn = ["side-left", "side-right"],
                },
                steps[1] with { Phase = "Frames", Caption = "Screw each shelf between the sides.", Caution = "Clamp before driving screws.", People = 2 },
                new AssemblyStep { Number = 3, TitleKey = "check-rails", Title = "Check the shelves", Phase = "Rails", Caption = "Slide a tote onto each shelf." },
            ];
        }

        if (StepLayout)
            steps[1] = steps[1] with
            {
                // The sides as they lie while being worked on, copied from the finished pieces.
                Layout = [.. parts.Take(2).Select((p, i) => p with
                {
                    Id = $"flat-{p.Id}", Min = new Vec3(0, 0, i * (depth + 2m)), Orientation = flat,
                })],
            };

        return new PlanResult
        {
            Parts = parts,
            Hardware = [new HardwareItem("SCR-158", "1 5/8\" wood screw", shelves * 4, HardwareUnit.Each)],
            Steps = steps,
            Summary =
            [
                new SingleSummaryValue("width", "Wide", isHeadline: true, width, SummaryUnit.Inches),
                new TableSummaryValue("shelfTops", "Shelf tops", isHeadline: false, ["Shelf", "Top"],
                    Enumerable.Range(0, shelves).Select(i => new SummaryCell[]
                        { new TextCell($"Shelf {i + 1}"), new NumberCell(i * spacing + t, SummaryUnit.Inches) })),
            ],
        };
    }

    // PartDimension.Width, named so it doesn't clash with the Width input above.
    private const PartDimension Width2 = PartDimension.Width;

    private static decimal ToteHeight(NormalizedInputs inputs, ReferenceValues reference) =>
        inputs.GetCatalogRef(Tote.Key) == CatalogRefInput.Custom
            ? inputs.GetNumber(CustomToteHeight.Key)!.Value
            : reference.GetTote(Tote.Key).HeightWithLid;

    private static decimal Spacing(NormalizedInputs inputs, ReferenceValues reference) =>
        ToteHeight(inputs, reference) + Clearance;

    private static decimal SideHeight(NormalizedInputs inputs, ReferenceValues reference) =>
        inputs.GetCount(Shelves.Key) * Spacing(inputs, reference);
}
