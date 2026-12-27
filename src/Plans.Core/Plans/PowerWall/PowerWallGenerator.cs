using Plans.Core.Results;
using G = Plans.Core.Plans.PowerWall.PowerWallGeometry;

namespace Plans.Core.Plans.PowerWall;

/// <summary>
/// The power wall's parts and summary (EP-Power-Wall/ST-01 Req 6 to 11); <see cref="PowerWallSteps"/> has the build.
/// The wall face is at Z 0, X runs right from the rack's left end.
/// </summary>
internal static class PowerWallGenerator
{
    // Flat: thickness up. Upright: thickness out from the wall. Side: thickness along the wall.
    public static readonly Orientation Flat = new(PartDimension.Length, PartDimension.Thickness, PartDimension.Width);
    public static readonly Orientation Upright = new(PartDimension.Length, PartDimension.Width, PartDimension.Thickness);
    public static readonly Orientation Side = new(PartDimension.Thickness, PartDimension.Length, PartDimension.Width);

    public static PlanResult Build(G g, string studSpacing)
    {
        var cut = CutParts(g);
        var parts = new List<Part>(cut);
        parts.AddRange(Screws(g));
        parts.AddRange(Studs(g));
        parts.AddRange(PowerWallGear.Parts(g));
        var (steps, hardware) = PowerWallSteps.Build(g, parts, studSpacing);

        return new PlanResult
        {
            Parts = parts,
            Steps = steps,
            Hardware = hardware,
            Summary = Summary(g, cut),
            Glance = PowerWallContent.Glance,
            Assembly = PowerWallContent.Assembly,
        };
    }

    /// <summary>Listed in the sheet layout's order, C, A, B, F, D, E, G, H (PW-D45), then the lip.</summary>
    public static List<Part> CutParts(G g)
    {
        var (t, iw, dv, h, s, y0) = (g.T, g.InnerWidth, g.ShelfDepth, g.Height, g.ChargerShelfLength, G.BottomHeight);
        var (ybk, zb, cw, length) = (g.ChargerShelfBackBottom, g.ChargerShelfBackZ, G.CleatWidth, g.CleatLength);
        var bevel = Slope.FromRiseRun(1m, 1m);
        var cleats = new SheetBlank("cleats", G.CleatStrip, length);

        return
        [
            Panel(g, "backer", "BK-01", "Backer", new(t, y0, t), new(iw, h, t), Upright, 13, new(0, 0, 6)),
            Panel(g, "bottom", "BT-01", "Slotted bottom", new(t, y0, zb), new(iw, t, dv), Flat, 9, new(0, -6, 10)) with
            {
                Cuts = [.. Enumerable.Range(0, g.Slots).Select(k =>
                    new Slot(SlotEdge.VMax, g.Pitch / 2 + k * g.Pitch, g.WidthOfSlot(k), G.SlotDepth))],
            },
            Panel(g, "top-shelf", "SH-01", "Top shelf", new(t, g.TopShelfUnderside, zb), new(iw, t, dv), Flat, 12, new(0, 9, 10)),
            TurnedWithShelf(g, Panel(g, "charger-shelf", "CS-01", "Charger shelf", new(t, ybk, zb), new(iw, t, s), Flat, 10, new(0, 3, 10))),
            Panel(g, "side-left", "SD-01", "Side, left", new(0, y0, t), new(t, h, g.Depth), Side, 9, new(-9, 0, 10)) with
            {
                Cuts = [new Hole(g.CordHoleCentre - y0, 2.25m, 1.5m)],
            },
            Panel(g, "side-right", "SD-02", "Side, right", new(g.Width - t, y0, t), new(t, h, g.Depth), Side, 9, new(9, 0, 10)),
            Panel(g, "unit-cleat", "CL-01", "Cleat", new(g.CleatLeft, g.RackCleatBottom, 0), new(length, cw, t), Upright, 14, new(0, 3, 3)) with
            {
                Cuts = [new Bevel(SlotEdge.VMin, bevel, LongFace.Back)],
                SheetBlank = cleats,
            },
            Panel(g, "wall-cleat", "CL-01", "Cleat", new(g.CleatLeft, g.WallCleatBottom, 0), new(length, cw, t), Upright, 16, new(0, 0, 0)) with
            {
                Cuts = [new Bevel(SlotEdge.VMax, bevel, LongFace.Front)],
                SheetBlank = cleats,
            },
            Panel(g, "spacer", "SP-01", "Bottom spacer", new(g.CleatLeft, y0, 0), new(length, cw, t), Upright, 15, new(0, -1, 3)),
            TurnedWithShelf(g, Panel(g, "lip", "LP-01", "Charger lip",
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
        Rotation = new(g.ShelfRun, flat.Orientation.ThicknessAxis == Axis.Y ? -g.ShelfRise : g.ShelfRise, PartDimension.Length),
    };

    private static Part Panel(
        G g, string id, string number, string name, Vec3 min, Vec3 size, Orientation orientation, int step, Vec3 explode) =>
        Make(id, number, name, PartRole.Cut, g.Plywood.Id, min, size, orientation, step, explode, Appearance.Sheet);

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

    public static List<SummaryValue> Summary(G g, IEnumerable<Part> cut)
    {
        var area = cut.Where(p => p.Stock == g.Plywood.Id).Sum(p => p.Length * p.Width) / 144;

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
