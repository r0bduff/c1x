using Plans.Core.Reference;
using Plans.Core.Results;
using G = Plans.Core.Plans.PowerWall.PowerWallGeometryV2;
using Gen = Plans.Core.Plans.PowerWall.PowerWallGenerator;

namespace Plans.Core.Plans.PowerWall;

/// <summary>
/// What the rack holds from version 2 (PW-D48), each a finished model from the tool library: drills and impact drivers
/// stand on their heads, chuck to the wall; the others hang nose down by the battery foot, and the jigsaw by its battery
/// in the last, wider slot. Nothing here is cut or purchased.
/// </summary>
internal static class PowerWallGearV2
{
    private const string Drill = "drill", Impact = "impact-driver", Multi = "multi-tool-hung", Grinder = "angle-grinder-hung", Jigsaw = "jigsaw-hung",
        Charger = "charger", Strip = "power-strip", Case = "bit-case", Small = "battery-compact", Large = "battery-large", Docked = "-docked";

    public static IReadOnlyList<string> ToolIds { get; } =
        [Drill, Impact, Multi, Grinder, Jigsaw, Charger, Strip, Case, Small, Large, Small + Docked, Large + Docked];

    /// <summary>Which tool each added slot shows (Robert, 2026-12-27), then a drill and an impact driver in turn.</summary>
    private static readonly string[] First = [Drill, Impact, Multi, Jigsaw, Grinder];

    /// <summary>From left to right.</summary>
    private static readonly string[] Row = [Drill, Impact, Multi, Grinder, Jigsaw];

    /// <summary>The narrowest rack with room for the strip on its backer.</summary>
    private const decimal StripRoom = 14m;

    public static bool HasStrip(G g) => g.InnerWidth >= StripRoom;

    public static IEnumerable<Part> Parts(G g, ReferenceValues reference)
    {
        var (t, zb, floor, front) = (g.T, g.ChargerShelfBackZ, PowerWallGeometry.BottomHeight + g.T, g.ChargerShelfBackZ + g.ShelfDepth);
        var shown = Enumerable.Range(0, g.Slots).Select(k => k < First.Length ? First[k] : First[(k - First.Length) % 2]).ToList();
        foreach (var (tool, slot) in Row.SelectMany(tool => shown.Where(tool.Equals)).Select((tool, slot) => (tool, slot)))
        {
            var facing = tool is Drill or Impact ? ToolFacing.NegativeZ : ToolFacing.PositiveZ;
            var (spec, at) = (reference.Tools[tool], new Vec3(t + g.SlotCentres[slot], floor, front));
            var min = From(at, Facing(spec, "hang", facing));
            yield return Place(tool, $"tool-{slot}", $"TL-{Array.IndexOf(First, tool) + 1:00}", spec.Name, min, new(0, 7, 16), facing);
            if (tool == Jigsaw)
                yield return Blade(From(min, new(0, 0, 0)), spec);
        }

        // On the shelf, flat before its turn, each against the lip.
        var (shelf, lip) = (g.ChargerShelfBackBottom + t, zb + g.ChargerShelfLength - g.LipThickness - 0.15m);
        for (var i = 0; i < g.Chargers; i++)
        {
            var middle = new Vec3(t + PowerWallGeometry.GearGap + i * G.ChargerSpace + (G.ChargerSpace - PowerWallGeometry.GearGap) / 2, shelf, lip - 2.75m);
            var pack = (i % 2 == 0 ? Small : Large) + Docked;
            yield return OnShelf(Place(Charger, $"charger-{i}", "CH-01", "Charger",
                From(middle, reference.Tools[Charger].Points["middle"]), new(0, 3, 16)));
            yield return OnShelf(Place(pack, $"charger-pack-{i}", $"BP-{i % 2 + 1:00}", "Battery pack",
                From(middle, reference.Tools[pack].Points["charger"]), new(0, 5, 18)));
        }

        for (var i = 0; i < g.SparePacks; i++)
        {
            var pack = reference.Tools[i % 2 == 0 ? Large : Small].Footprint;
            yield return OnShelf(Place(i % 2 == 0 ? Large : Small, $"spare-pack-{i}", $"BP-{i % 2 + 3:00}", "Battery pack",
                new(t + PowerWallGeometry.GearGap + g.Chargers * G.ChargerSpace + i * G.PackSpace, shelf, lip - pack.Depth), new(0, 5, 18)));
        }

        if (HasStrip(g))
            yield return Place(Strip, "strip", "PS-01", "Power strip",
                new(t + 0.4m, g.ChargerShelfBackBottom + 1.125m, zb), new(0, 3, 18));

        // Bit cases on the top shelf, as many as fit of two.
        var size = reference.Tools[Case].Footprint;
        for (var i = 0; i < 2; i++)
        {
            var x = t + 0.6m + i * (size.Width + 0.7m);
            if (x + size.Width <= g.Width - t - 0.3m)
                yield return Place(Case, $"case-{i}", "BC-01", "Bit case", new(x, g.TopShelfUnderside + t, front - size.Depth - 0.25m), new(0, 6, 18));
        }

        Part Place(string tool, string id, string number, string name, Vec3 min, Vec3 explode, ToolFacing facing = ToolFacing.PositiveZ) =>
            ToolPart.Place(reference, tool, min, id, number, name, AssembleStyle.SlideIn, step: 0, facing, group: id, explode: explode);
        Part OnShelf(Part flat) => Gen.TurnedWithShelf(g, flat);
    }

    /// <summary>The low corner of a tool with this point of it at <paramref name="at"/>.</summary>
    public static Vec3 From(Vec3 at, Vec3 point) => new(at.X - point.X, at.Y - point.Y, at.Z - point.Z);

    /// <summary>A named point as it lies once the tool faces the way it is placed.</summary>
    public static Vec3 Facing(ToolSpec tool, string point, ToolFacing facing) => tool.Points[point] is var at && facing == ToolFacing.NegativeZ
        ? new(tool.Footprint.Width - at.X, at.Y, tool.Footprint.Depth - at.Z) : at;

    /// <summary>The hung jigsaw's blade, which its model leaves out, as slanted as the jigsaw.</summary>
    private static Part Blade(Vec3 min, ToolSpec jigsaw)
    {
        var (size, middle) = (new Vec3(0.06m, 0.32m, 3.4m), jigsaw.Points["blade"]);
        return Gen.Make("tool-blade", "TL-06", "Jigsaw blade", PartRole.Reference, "jigsaw-blade",
            new(min.X + middle.X - size.X / 2, min.Y + middle.Y - size.Y / 2, min.Z + middle.Z - size.Z / 2), size,
            new(PartDimension.Thickness, PartDimension.Width, PartDimension.Length), step: 0, explode: new(0, 7, 16), Appearance.BrightMetal)
            with { Rotation = new(0.936m, 0.352m), Assemble = AssembleStyle.SlideIn };
    }
}
