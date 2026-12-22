using Plans.Core.Results;
using G = Plans.Core.Plans.PowerWall.PowerWallGeometry;
using Gen = Plans.Core.Plans.PowerWall.PowerWallGenerator;

namespace Plans.Core.Plans.PowerWall;

/// <summary>
/// The gear shown on the rack and never cut (PW-D43): the concept model's <c>tool()</c>, <c>charger()</c>,
/// <c>pack()</c>, power strip and bit case boxes, cylinders and outlines. Each object's pieces share a group.
/// </summary>
internal static class PowerWallGear
{
    private const int Step = 18;

    private const Appearance Body = Appearance.ReferenceBody;
    private const Appearance Accent = Appearance.ReferenceAccent;
    private const Appearance Metal = Appearance.Metal;

    private static readonly Orientation AlongY = new(PartDimension.Thickness, PartDimension.Length, PartDimension.Width);
    private static readonly Orientation AlongZ = new(PartDimension.Thickness, PartDimension.Width, PartDimension.Length);

    /// <summary>One object: everything its boxes share.</summary>
    private sealed record Item(List<Part> Parts, string Group, string Number, string Name, string Stock, Vec3 Explode)
    {
        public Part Make(string suffix, Appearance look, Vec3 min, Vec3 size, Orientation? orientation = null) =>
            Gen.Make($"{Group}-{suffix}", Number, Name, PartRole.Reference, Stock, min, size, orientation ?? Gen.Flat,
                Step, Explode, look) with { Group = Group };

        public void Add(string suffix, Appearance look, Vec3 min, Vec3 size) => Parts.Add(Make(suffix, look, min, size));
    }

    public static List<Part> Parts(G g)
    {
        var parts = new List<Part>();
        var (t, iw, zb) = (g.T, g.InnerWidth, g.ChargerShelfBackZ);

        // A handle sits 2.1 in from the front of the bottom.
        var zc = zb + g.ShelfDepth - 2.1m;
        for (var k = 0; k < g.Slots; k++)
            Tool(parts, k, t + g.Pitch / 2 + k * g.Pitch, G.BottomHeight + t, zc, t);

        // On the shelf, flat before its turn: the gear's front is just behind the lip.
        var front = zb + g.ChargerShelfLength - t - 0.25m;
        var shelfTop = g.ChargerShelfBackBottom + t;
        for (var i = 0; i < g.Chargers; i++)
        {
            var x = t + G.GearGap + i * (G.ChargerWidth + G.GearGap);
            var back = front - G.ChargerLength;
            Charger(g, parts, i, x, shelfTop, back);
            Pack(g, new(parts, $"charger-pack-{i}", "BP-01", "Battery pack", "battery-pack", new(0, 4, 16)),
                x + G.ChargerWidth / 2, shelfTop + G.ChargerHeight, back + 0.2m, seated: true);
        }

        var spares = t + G.GearGap + g.Chargers * (G.ChargerWidth + G.GearGap);
        for (var k = 0; k < g.SparePacks; k++)
            Pack(g, new(parts, $"spare-pack-{k}", "BP-01", "Battery pack", "battery-pack", new(0, 4, 16)),
                spares + k * (g.Pack.Width + G.GearGap) + g.Pack.Width / 2, shelfTop, front - g.Pack.Length, seated: false);

        // The power strip on the backer, behind the charger shelf.
        var strip = new Item(parts, "strip", "PS-01", "Power strip", "power-strip", new(0, 3, 18));
        var stripLength = Math.Min(iw - 1, 12);
        var stripY = g.ChargerShelfBackBottom + t * g.Cos;
        strip.Add("body", Body, new(t + 0.5m, stripY + 0.4m, zb), new(stripLength, 2.25m, 1.5m));
        strip.Add("switch", Accent, new(t + 0.5m + stripLength - 1.4m, stripY + 0.9m, zb + 1.5m), new(0.9m, 1.25m, 0.2m));

        for (var i = 0; i < 2; i++)
            BitCase(g, parts, i);

        return parts;
    }

    private static void Charger(G g, List<Part> parts, int i, decimal x, decimal y, decimal z)
    {
        var item = new Item(parts, $"charger-{i}", "CH-01", "Charger", "charger", new(0, 3, 16));
        var top = y + G.ChargerHeight - 0.15m;

        void Add(string suffix, Appearance look, Vec3 min, Vec3 size) =>
            parts.Add(Gen.TurnedWithShelf(g, item.Make(suffix, look, min, size)));

        Add("body", Body, new(x, y, z), new(G.ChargerWidth, G.ChargerHeight - 0.15m, G.ChargerLength));
        Add("dock", Body, new(x + 0.7m, top, z + 0.2m), new(G.ChargerWidth - 1.4m, 0.15m, G.ChargerLength - 1.6m));
        Add("label", Accent, new(x + G.ChargerWidth - 1.6m, top, z + G.ChargerLength - 1.3m), new(1.3m, 0.06m, 1.1m));
    }

    /// <summary>A pack in four layers, listed from its base up as it stands; seated on a charger it is upside down.</summary>
    private static void Pack(G g, Item item, decimal cx, decimal y, decimal z, bool seated)
    {
        var (length, width, height) = g.Pack;

        void Add(string suffix, Appearance look, decimal from, decimal to, decimal w, decimal l, decimal dz) =>
            item.Parts.Add(Gen.TurnedWithShelf(g, item.Make(suffix, look,
                new(cx - w / 2, seated ? y + height - to : y + from, z + (seated ? length - dz - l : dz)),
                new(w, to - from, l))));

        Add("base", Body, 0, 0.5m * height, width, length, 0);
        Add("house", Accent, 0.5m * height, 0.82m * height, width - 0.06m, length - 0.06m, 0.03m);
        Add("rail", Accent, 0.82m * height, height, 0.62m * width, 0.78m * length, length * 0.22m - 0.06m);
        Add("button", Body, 0.82m * height, 0.95m * height, 0.8m, 0.45m, 0.12m);
    }

    /// <summary>
    /// The tool in slot k. Drills and impact drivers stand on their heads on the bottom, chuck toward the wall;
    /// multi-tools and grinders hang by the battery foot. <paramref name="yr"/> is the top of the slotted bottom.
    /// </summary>
    private static void Tool(List<Part> parts, int k, decimal cx, decimal yr, decimal zc, decimal t)
    {
        var (number, stock, name) = (k % 4) switch
        {
            0 => ("TL-01", "drill", "Drill"),
            1 => ("TL-02", "impact-driver", "Impact driver"),
            2 => ("TL-03", "multi-tool", "Multi-tool"),
            _ => ("TL-04", "grinder", "Angle grinder"),
        };
        var item = new Item(parts, $"tool-{k}", number, name, stock, new(0, 7, 16));

        // x is across from the slot's centre; y and z run between two world coordinates.
        Part Box(string suffix, Appearance look, decimal x0, decimal x1, decimal ya, decimal yb, decimal za, decimal zb,
            Orientation? orientation = null) =>
            item.Make(suffix, look, new(cx + x0, Math.Min(ya, yb), Math.Min(za, zb)),
                new(x1 - x0, Math.Abs(yb - ya), Math.Abs(zb - za)), orientation);

        void Add(string suffix, Appearance look, decimal x0, decimal x1, decimal ya, decimal yb, decimal za, decimal zb) =>
            parts.Add(Box(suffix, look, x0, x1, ya, yb, za, zb));

        void Cylinder(string suffix, Appearance look, Orientation along, decimal diameter, decimal ya, decimal yb, decimal za, decimal zb) =>
            parts.Add(Box(suffix, look, -diameter / 2, diameter / 2, ya, yb, za, zb, along) with { Shape = PartShape.Cylinder });

        if (k % 4 < 2)
        {
            // u runs toward the chuck (toward the wall), v up from the bottom's top face.
            decimal Z(decimal u) => zc - u;
            decimal Y(decimal v) => yr + v;
            var front = k % 4 == 0 ? 2.7m : 2.4m;

            parts.Add(Box("head", Accent, -1.3m, 1.3m, Y(0), Y(3), Z(front), Z(-1.2m), Gen.Side) with { Cuts = Chamfer(0.4375m) });
            parts.Add(Box("cap", Body, -1.2m, 1.2m, Y(0.2m), Y(2.8m), Z(-0.6m), Z(-1.5m), Gen.Side) with { Cuts = Chamfer(0.3125m) });
            foreach (var (v, n) in new[] { (1m, 1), (1.5m, 2), (2m, 3) })
                Add($"vent-{n}", Body, -0.7m, 0.7m, Y(v), Y(v + 0.18m), Z(-1.52m), Z(-1.45m));
            Add("badge-l", Body, -1.34m, -1.3m, Y(1.05m), Y(2.35m), Z(-0.9m), Z(1.9m));
            Add("badge-r", Body, 1.3m, 1.34m, Y(1.05m), Y(2.35m), Z(-0.9m), Z(1.9m));

            if (k % 4 == 0)
            {
                Add("gearbox", Body, -1.15m, 1.15m, Y(0.35m), Y(2.75m), Z(2.6m), Z(3.9m));
                Cylinder("clutch", Body, AlongZ, 2.2m, Y(0.45m), Y(2.65m), Z(3.9m), Z(4.4m));
                Cylinder("chuck", Body, AlongZ, 1.55m, Y(0.775m), Y(2.325m), Z(4.4m), Z(5.7m));
                Cylinder("tip", Metal, AlongZ, 0.9m, Y(1.1m), Y(2m), Z(5.7m), Z(6m));
            }
            else
            {
                Add("anvil", Body, -1.15m, 1.15m, Y(0.3m), Y(2.7m), Z(2.3m), Z(3.4m));
                Cylinder("nose", Metal, AlongZ, 1.5m, Y(0.75m), Y(2.25m), Z(3.4m), Z(3.9m));
                Cylinder("collet", Body, AlongZ, 0.8m, Y(1.1m), Y(1.9m), Z(3.9m), Z(4.7m));
            }

            // The grip leans: 1.9 across at the head, 1.85 at the foot and shifted toward the wall.
            parts.Add(Box("grip", Body, -0.625m, 0.625m, Y(-4.9m), Y(0.15m), Z(1.1m), Z(-0.95m), Gen.Side) with
            {
                Cuts = [new Clip(ClipCorner.UMaxVMin, 5.05m, 0.15m), new Clip(ClipCorner.UMinVMax, 5.05m, 0.2m)],
            });
            Add("trigger", Body, -0.28m, 0.28m, Y(-0.45m), Y(-1.5m), Z(0.9m), Z(1.45m));
            Add("stripe-l", Accent, -0.66m, -0.62m, Y(-1.2m), Y(-3.9m), Z(-0.55m), Z(0.25m));
            Add("stripe-r", Accent, 0.62m, 0.66m, Y(-1.2m), Y(-3.9m), Z(-0.55m), Z(0.25m));
            Add("foot", Accent, -1.25m, 1.25m, Y(-5.7m), Y(-4.85m), Z(-1.5m), Z(2.25m));
            Add("rails", Body, -1m, 1m, Y(-5.95m), Y(-5.7m), Z(-1.3m), Z(2m));
            return;
        }

        // Hangs by the foot: the foot on the bottom, the neck down through the slot, the body below.
        var under = yr - t;
        Add("foot", Accent, -1.25m, 1.25m, yr, yr + 0.85m, zc - 1.6m, zc + 1.9m);
        Add("rails", Body, -1m, 1m, yr + 0.85m, yr + 1.05m, zc - 1.4m, zc + 1.6m);
        Add("neck", Body, -0.625m, 0.625m, under - 1.2m, yr, zc - 0.9m, zc + 0.9m);

        if (k % 4 == 2)
        {
            Add("body", Body, -0.85m, 0.85m, under - 5.2m, under - 1.2m, zc - 1m, zc + 1m);
            Add("stripe-l", Accent, -0.89m, -0.85m, under - 4.6m, under - 1.8m, zc - 0.5m, zc + 0.3m);
            Add("stripe-r", Accent, 0.85m, 0.89m, under - 4.6m, under - 1.8m, zc - 0.5m, zc + 0.3m);
            Add("motor", Accent, -1m, 1m, under - 8.6m, under - 5.2m, zc - 1.2m, zc + 1.2m);
            Add("badge-l", Body, -1.04m, -1m, under - 7.9m, under - 5.9m, zc - 0.8m, zc + 0.8m);
            Add("badge-r", Body, 1m, 1.04m, under - 7.9m, under - 5.9m, zc - 0.8m, zc + 0.8m);
            Add("head", Body, -0.95m, 0.95m, under - 10m, under - 8.6m, zc - 1.2m, zc + 1.7m);
            Cylinder("clamp", Metal, AlongY, 1.1m, under - 10.35m, under - 10m, zc + 0.2m, zc + 1.3m);
            Add("blade", Metal, -0.65m, 0.65m, under - 10.42m, under - 10.35m, zc + 0.3m, zc + 3.1m);
            return;
        }

        Cylinder("body", Body, AlongY, 1.9m, under - 5m, under - 1.2m, zc - 0.95m, zc + 0.95m);
        Cylinder("motor", Accent, AlongY, 2.5m, under - 9m, under - 5m, zc - 1.25m, zc + 1.25m);
        Add("switch", Body, -0.3m, 0.3m, under - 8.6m, under - 6.8m, zc + 1.15m, zc + 1.4m);
        Add("head", Body, -1.1m, 1.1m, under - 10.6m, under - 9m, zc - 1.3m, zc + 1.6m);
        var hub = under - 9.8m;
        // The half-round guard, its two top corners clipped.
        parts.Add(Box("guard", Metal, -2.45m, 2.45m, hub, hub + 2.45m, zc + 1.6m, zc + 1.9m, Gen.Upright) with
        {
            Cuts = [new Clip(ClipCorner.UMinVMax, 1.4375m, 1.4375m), new Clip(ClipCorner.UMaxVMax, 1.4375m, 1.4375m)],
        });
        Cylinder("wheel", Body, AlongZ, 4.5m, hub - 2.25m, hub + 2.25m, zc + 1.9m, zc + 2.15m);
        Cylinder("nut", Metal, AlongZ, 0.9m, hub - 0.45m, hub + 0.45m, zc + 2.15m, zc + 2.35m);
    }

    /// <summary>All four corners of a face clipped, for the concept's rounded outlines.</summary>
    private static Cut[] Chamfer(decimal by) => [.. Enum.GetValues<ClipCorner>().Select(corner => new Clip(corner, by, by))];

    /// <summary>A bit case on the top shelf: orange base, lid, black latch, bit holders and bits.</summary>
    private static void BitCase(G g, List<Part> parts, int i)
    {
        var item = new Item(parts, $"case-{i}", "BC-01", "Bit case", "bit-case", new(0, 6, 18));
        const decimal depth = 6.25m;
        var width = Math.Min(8, (g.InnerWidth - 1.5m) / 2);
        var (x, y, z) = (g.T + 0.5m + i * (width + 0.5m), g.TopShelfUnderside + g.T, g.T + g.Depth - 7);

        item.Add("base", Accent, new(x, y, z), new(width, 1.1m, depth));
        // The plain body look until the shared see-through look covers reference parts (ST-01 Assumptions).
        item.Add("lid", Body, new(x + 0.05m, y + 1.1m, z + 0.05m), new(width - 0.1m, 1.15m, depth - 0.1m));

        var row = (width - 1.2m) / 3;
        for (var r = 0; r < 3; r++)
        {
            var rx = x + 0.6m + r * row;
            item.Add($"holder-{r}", Body, new(rx + 0.1m, y + 0.6m, z + 0.6m), new(row - 0.2m, 0.9m, depth - 1.6m));
            var bits = Math.Max(2, (int)decimal.Floor((row - 0.4m) / 0.45m));
            for (var b = 0; b < bits; b++)
                parts.Add(item.Make($"bit-{r}-{b}", r == 1 ? Appearance.BrightMetal : Metal,
                    new(rx + 0.25m + b * 0.45m, y + 1.5m, z + 0.8m), new(0.3m, 0.3m, depth - 2.4m), AlongZ)
                    with { Shape = PartShape.Cylinder });
        }

        item.Add("latch", Body, new(x + width / 2 - 1.1m, y + 0.7m, z + depth), new(2.2m, 1.3m, 0.3m));
    }
}
