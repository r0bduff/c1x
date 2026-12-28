using Plans.Core.Results;
using static Plans.Core.Results.PartDimension;

namespace Plans.Core.Tests.Results;

/// <summary>
/// Builds results for the checker tests. <see cref="Valid"/> mixes both paper-test plans: tote
/// wall lumber and a tote, an organizer side panel with a hole, a slot and a clip, two three-box
/// drills, and a turned brace (CR-A). Each test breaks one thing in a copy of it.
/// </summary>
internal static class SampleResults
{
    public static readonly Orientation AlongX_FlatOnFloor = new(Length, Thickness, Width); // stringer
    public static readonly Orientation Upright = new(Thickness, Length, Width);            // upright, side panel
    public static readonly Orientation AlongZ_OnEdge = new(Thickness, Width, Length);      // rail
    public static readonly Orientation ToteUpright = new(Width, Thickness, Length);         // tote, drill boxes
    public static readonly Orientation FlatInXY = new(Length, Width, Thickness);           // brace, backer

    public static Part Lumber(string id, string number, decimal length, Orientation orientation, Vec3 min, int step,
        decimal width = 3.5m) => new()
    {
        Id = id,
        PartNumber = number,
        Name = id,
        Role = PartRole.Cut,
        Stock = "2x4",
        Length = length,
        Width = width,
        Thickness = 1.5m,
        Min = min,
        Orientation = orientation,
        Appearance = Appearance.Lumber,
        Assemble = AssembleStyle.Grow,
        Step = step,
    };

    /// <summary>Organizer side: 21 1/4 × 10 × 3/4 plywood standing in the Y–Z plane (u = Y, v = Z).</summary>
    public static Part Panel(string id = "side-left", string number = "K-01", IEnumerable<Cut>? cuts = null) => new()
    {
        Id = id,
        PartNumber = number,
        Name = "Side",
        Role = PartRole.Cut,
        Stock = "ply-3-4",
        Length = 21.25m,
        Width = 10m,
        Thickness = 0.75m,
        Min = new Vec3(id == "side-left" ? 120m : 121m, 0m, 0m),
        Orientation = Upright,
        Cuts = cuts?.ToList() ?? [.. PanelCuts()],
        Appearance = Appearance.Sheet,
        Assemble = AssembleStyle.SlideIn,
        Step = 2,
    };

    public static Cut[] PanelCuts() =>
    [
        new Hole(14m, 5m, 1.5m),
        new Slot(SlotEdge.UMin, 5m, 1.75m, 6m),
        new Clip(ClipCorner.UMaxVMax, 2.25m, 5m),
    ];

    public static Part Tote(string id = "tote-b0-r1") => new()
    {
        Id = id,
        PartNumber = "B-01",
        Name = "Tote",
        Role = PartRole.Reference,
        Stock = "greenmade-27",
        Length = 30m,
        Width = 20.25m,
        Thickness = 14.5m,
        Min = new Vec3(1.875m, 3m, 0m),
        Orientation = ToteUpright,
        Appearance = Appearance.Container,
        Assemble = AssembleStyle.SlideIn,
        Step = 3,
        ContainerHints = new ContainerHints(12.875m, 1.25m, 1m, 1.25m),
    };

    /// <summary>One drill: head, handle and battery sharing a group id and part number T-01.</summary>
    public static Part[] Drill(int k, decimal x = 150m) =>
    [
        DrillBox($"drill-{k}-head", $"drill-{k}", 6.5m, 2.5m, 2.75m, new Vec3(x + 6m * k, 8m, 0m), Appearance.ReferenceBody),
        DrillBox($"drill-{k}-handle", $"drill-{k}", 1.5m, 1.25m, 5.75m, new Vec3(x + 6m * k, 2.25m, 0.75m), Appearance.ReferenceBody),
        DrillBox($"drill-{k}-battery", $"drill-{k}", 4.5m, 3m, 3m, new Vec3(x + 6m * k, 0m, 0m), Appearance.ReferenceAccent),
    ];

    public static Part DrillBox(string id, string group, decimal l, decimal w, decimal t, Vec3 min, Appearance appearance) => new()
    {
        Id = id,
        PartNumber = "T-01",
        Name = "Drill",
        Role = PartRole.Reference,
        Stock = "cordless-drill",
        Length = l,
        Width = w,
        Thickness = t,
        Min = min,
        Orientation = ToteUpright,
        Appearance = appearance,
        Assemble = AssembleStyle.Drop,
        Step = 3,
        Group = group,
    };

    /// <summary>A 10 × 2 × 1 1/2 board turned 3-4-5 in the X–Y plane, lowest corner on the floor.</summary>
    public static Part Brace(decimal minY = 0m) => new()
    {
        Id = "brace-1",
        PartNumber = "X-01",
        Name = "Back brace",
        Role = PartRole.Cut,
        Stock = "2x4",
        Length = 10m,
        Width = 2m,
        Thickness = 1.5m,
        Min = new Vec3(130m, minY, -1.5m),
        Orientation = FlatInXY,
        Rotation = new InPlaneRotation(4m, 3m),
        Appearance = Appearance.Lumber,
        Assemble = AssembleStyle.Drop,
        Step = 1,
    };

    public static PlanResult Valid() => new()
    {
        Parts =
        [
            Lumber("stringer-bottom-back", "S-01", 114m, AlongX_FlatOnFloor, new Vec3(0m, 0m, 0m), 1),
            Lumber("stringer-top-back", "S-01", 114m, AlongX_FlatOnFloor, new Vec3(0m, 83m, 0m), 1),
            Lumber("upright-0-back", "U-01", 81.5m, Upright, new Vec3(0m, 1.5m, 0m), 1),
            Lumber("upright-1-back", "U-01", 81.5m, Upright, new Vec3(22.5m, 1.5m, 0m), 1),
            Brace(),
            Lumber("rail-b0-r1-L", "R-01", 30m, AlongZ_OnEdge, new Vec3(1.5m, 14.1875m, 0m), 2, width: 1.6875m),
            Panel(),
            Tote(),
            .. Drill(1),
            .. Drill(2),
        ],
        Hardware =
        [
            new HardwareItem("screw-3in", "3 in construction screws", 48, HardwareUnit.Each),
            new HardwareItem("screw-2-5in", "2 1/2 in construction screws", 200, HardwareUnit.Each, "4 per rail"),
        ],
        Steps =
        [
            Step(1, ["S-01", "U-01", "X-01"], ["screw-3in"]),
            Step(2, ["R-01", "K-01"], ["screw-2-5in"]),
            Step(3, ["B-01", "T-01"], []),
        ],
        Summary =
        [
            new SingleSummaryValue("overallWidth", "Wide", true, 114m, SummaryUnit.Inches),
            new TableSummaryValue("railHeights", "Rail heights", false, ["Row", "Rail top"],
                [[new NumberCell(1m, SummaryUnit.Count), new NumberCell(15.875m, SummaryUnit.Inches)]]),
        ],
    };

    public static AssemblyStep Step(int number, string[] partNumbers, string[] hardwareCodes) => new()
    {
        Number = number,
        TitleKey = $"step-{number}",
        Title = $"Step {number}",
        PartNumbers = partNumbers,
        HardwareCodes = hardwareCodes,
    };

    /// <summary>A copy of <paramref name="result"/> with the part <paramref name="id"/> changed.</summary>
    public static PlanResult WithPart(this PlanResult result, string id, Func<Part, Part> change) =>
        result with { Parts = result.Parts.Select(p => p.Id == id ? change(p) : p).ToList() };

    public static PlanResult WithParts(this PlanResult result, params Part[] extra) =>
        result with { Parts = [.. result.Parts, .. extra] };

    public static PlanResult WithStep(this PlanResult result, int number, Func<AssemblyStep, AssemblyStep> change) =>
        result with { Steps = result.Steps.Select(s => s.Number == number ? change(s) : s).ToList() };
}
