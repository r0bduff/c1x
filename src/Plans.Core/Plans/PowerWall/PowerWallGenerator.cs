using Plans.Core.Results;
using G = Plans.Core.Plans.PowerWall.PowerWallGeometry;

namespace Plans.Core.Plans.PowerWall;

/// <summary>
/// The power wall's parts and summary (EP-Power-Wall/ST-01 Req 6 to 11). The wall face is at Z 0, X runs right from
/// the rack's left end.
/// </summary>
internal static class PowerWallGenerator
{
    // Flat: thickness up. Upright: thickness out from the wall. Side: thickness along the wall.
    public static readonly Orientation Flat = new(PartDimension.Length, PartDimension.Thickness, PartDimension.Width);
    public static readonly Orientation Upright = new(PartDimension.Length, PartDimension.Width, PartDimension.Thickness);
    public static readonly Orientation Side = new(PartDimension.Thickness, PartDimension.Length, PartDimension.Width);

    /// <summary>The step titles of ST-02 Req 1; ST-02 adds their words. A part's step is the one that adds it.</summary>
    private static readonly string[] Steps =
    [
        "Check your tools", "Find the studs", "Cut the sheet into strips", "Cut the strips into parts",
        "Rip the cleats, cut the lip", "Drill the slot holes", "Cut the slots open", "Mark the sides", "Fix the bottom",
        "Set the charger shelf", "Add the lip", "Set the top shelf", "Glue in the backer", "Fix the rack cleat",
        "Add the bottom spacer", "Anchor the wall cleat", "Hang the rack", "Load the rack",
    ];

    public static PlanResult Build(G g)
    {
        var cut = CutParts(g);
        var parts = new List<Part>(cut);
        parts.AddRange(Screws(g));
        parts.AddRange(Studs(g));
        parts.AddRange(PowerWallGear.Parts(g));

        return new PlanResult
        {
            Parts = parts,
            Steps = [.. Steps.Select((title, i) => new AssemblyStep
            {
                Number = i + 1,
                TitleKey = $"power-wall-{i + 1}",
                Title = title,
                PartNumbers = [.. parts.Where(p => p.Step == i + 1).Select(p => p.PartNumber).Distinct()],
            })],
            Hardware = Hardware(g),
            Summary = Summary(g, cut),
        };
    }

    /// <summary>Listed in the sheet layout's order, C, A, B, F, D, E, G, H (PW-D45), then the lip.</summary>
    private static List<Part> CutParts(G g)
    {
        var (t, iw, dv, h, s, y0) = (g.T, g.InnerWidth, g.ShelfDepth, g.Height, g.ChargerShelfLength, G.BottomHeight);
        var (ybk, zb, cw, length) = (g.ChargerShelfBackBottom, g.ChargerShelfBackZ, G.CleatWidth, g.CleatLength);
        var bevel = Slope.FromRiseRun(1m, 1m);
        var cleats = new SheetBlank("cleats", G.CleatStrip, length);

        return
        [
            Panel("backer", "BK-01", "Backer", new(t, y0, t), new(iw, h, t), Upright, 13, new(0, 0, 6)),
            Panel("bottom", "BT-01", "Slotted bottom", new(t, y0, zb), new(iw, t, dv), Flat, 9, new(0, -6, 10)) with
            {
                Cuts = [.. Enumerable.Range(0, g.Slots).Select(k =>
                    new Slot(SlotEdge.VMax, g.Pitch / 2 + k * g.Pitch, G.SlotWidth, G.SlotDepth))],
            },
            Panel("top-shelf", "SH-01", "Top shelf", new(t, g.TopShelfUnderside, zb), new(iw, t, dv), Flat, 12, new(0, 9, 10)),
            TurnedWithShelf(g, Panel("charger-shelf", "CS-01", "Charger shelf", new(t, ybk, zb), new(iw, t, s), Flat, 10, new(0, 3, 10))),
            Panel("side-left", "SD-01", "Side, left", new(0, y0, t), new(t, h, g.Depth), Side, 9, new(-9, 0, 10)) with
            {
                Cuts = [new Hole(g.CordHoleCentre - y0, 2.25m, 1.5m)],
            },
            Panel("side-right", "SD-02", "Side, right", new(g.Width - t, y0, t), new(t, h, g.Depth), Side, 9, new(9, 0, 10)),
            Panel("unit-cleat", "CL-01", "Cleat", new(0, g.RackCleatBottom, 0), new(length, cw, t), Upright, 14, new(0, 3, 3)) with
            {
                Cuts = [new Bevel(SlotEdge.VMin, bevel, LongFace.Back)],
                SheetBlank = cleats,
            },
            Panel("wall-cleat", "CL-01", "Cleat", new(0, g.WallCleatBottom, 0), new(length, cw, t), Upright, 16, new(0, 0, 0)) with
            {
                Cuts = [new Bevel(SlotEdge.VMax, bevel, LongFace.Front)],
                SheetBlank = cleats,
            },
            Panel("spacer", "SP-01", "Bottom spacer", new(0, y0, 0), new(length, cw, t), Upright, 15, new(0, -1, 3)),
            TurnedWithShelf(g, Panel("lip", "LP-01", "Charger lip",
                new(t, ybk + t, zb + s - g.LipThickness), new(iw, g.LipHeight, g.LipThickness), Upright, 11, new(0, 4, 13))
                with { Stock = PowerWallV1.LipStock, Appearance = Appearance.Lumber }),
        ];
    }

    /// <summary>A part of <paramref name="size"/> in world axes, its blank dimensions read through the orientation.</summary>
    public static Part Make(
        string id, string number, string name, PartRole role, string stock, Vec3 min, Vec3 size, Orientation orientation,
        int? step, Vec3? explode, Appearance appearance) => new()
    {
        Id = id, PartNumber = number, Name = name, Role = role, Stock = stock,
        Length = size.Along(orientation.AxisOf(PartDimension.Length)),
        Width = size.Along(orientation.AxisOf(PartDimension.Width)),
        Thickness = size.Along(orientation.ThicknessAxis),
        Min = min, Orientation = orientation, Step = step, Explode = explode,
        Appearance = appearance, Assemble = AssembleStyle.Drop,
    };

    /// <summary>
    /// Turns a part lying flat on the charger shelf down with it, about its length axis, front edge down (PW-D37). The
    /// rise's sign follows the part: a positive one turns from the width axis toward the thickness axis.
    /// </summary>
    public static Part TurnedWithShelf(G g, Part flat) => flat with
    {
        Min = g.Turned(flat.Min, flat.Size),
        Rotation = new(G.ShelfRun, flat.Orientation.ThicknessAxis == Axis.Y ? -G.ShelfRise : G.ShelfRise, PartDimension.Length),
    };

    private static Part Panel(
        string id, string number, string name, Vec3 min, Vec3 size, Orientation orientation, int step, Vec3 explode) =>
        Make(id, number, name, PartRole.Cut, PowerWallV1.PlywoodStock, min, size, orientation, step, explode, Appearance.Sheet);

    /// <summary>Two stud screw heads in the wall cleat at each stud (PW-D27).</summary>
    private static IEnumerable<Part> Screws(G g) => g.Studs.SelectMany((x, i) =>
        new[] { 0.8m, G.CleatWidth - 1.2m }.Select((up, j) =>
            Make($"wall-screw-{i}-{j + 1}", "HW-01", "Screw head", PartRole.Hardware, "wall-screw",
                new(x - 0.2m, g.WallCleatBottom + up, g.T - 0.06m), new(0.4m, 0.4m, 0.06m),
                new(PartDimension.Thickness, PartDimension.Width, PartDimension.Length), 16, new(0, 0, 0), Appearance.Metal)
            with { Shape = PartShape.Cylinder }));

    /// <summary>The used studs, from below the hanging tools to above the rack (PW-D26).</summary>
    private static IEnumerable<Part> Studs(G g)
    {
        var low = G.BottomHeight - 16;
        return g.Studs.Select((x, i) => Make($"stud-{i}", "WS-01", "Stud", PartRole.Context, "stud",
            new(x - 0.75m, low, -4), new(1.5m, g.Top + 6 - low, 3.5m), Side, step: null, explode: null, Appearance.Wall));
    }

    /// <summary>ST-02 Req 3: glue, the screws per joint of steps 9 to 15, and the stud screws.</summary>
    private static List<HardwareItem> Hardware(G g)
    {
        static int PerJoint(decimal length) => Math.Max(2, (int)decimal.Ceiling(length / 6) + 1);
        var across = PerJoint(g.InnerWidth);
        var long158 = 4 * PerJoint(g.ShelfDepth) + 2 * PerJoint(g.ChargerShelfLength) + 2 * PerJoint(g.Height) + 4 * across;

        return
        [
            new("wood-glue", "Wood glue, 8 fl oz bottle", 1, HardwareUnit.Each),
            new("wood-screw-1-5-8in", "#8 x 1 5/8\" wood screws", long158, HardwareUnit.Each),
            new("wood-screw-1-1-4in", "#8 x 1 1/4\" wood screws", 2 * across, HardwareUnit.Each),
            new("wall-screw", "1/4 x 3 1/2\" flat-head structural screws", 2 * g.Studs.Count, HardwareUnit.Each),
        ];
    }

    private static List<SummaryValue> Summary(G g, IEnumerable<Part> cut)
    {
        var area = cut.Where(p => p.Stock == PowerWallV1.PlywoodStock).Sum(p => p.Length * p.Width) / 144;

        return
        [
            new SingleSummaryValue("overallWidth", "Wide", true, g.Width, SummaryUnit.Inches),
            new SingleSummaryValue("toolCount", "Tools", true, g.Slots, SummaryUnit.Count) { ShowInHolds = true },
            new SingleSummaryValue("overallHeight", "Tall", false, g.Height, SummaryUnit.Inches),
            new SingleSummaryValue("overallDepth", "Deep", false, g.Depth + g.T, SummaryUnit.Inches),
            new SingleSummaryValue("chargerCount", "Chargers", false, g.Chargers, SummaryUnit.Count),
            new SingleSummaryValue("sparePackCount", "Spare packs", false, g.SparePacks, SummaryUnit.Count),
            new SingleSummaryValue("studCount", "Studs", false, g.Studs.Count, SummaryUnit.Count),
            new SingleSummaryValue("plywoodArea", "Plywood", false, Math.Ceiling(area * 10) / 10, SummaryUnit.SquareFeet),
        ];
    }
}
