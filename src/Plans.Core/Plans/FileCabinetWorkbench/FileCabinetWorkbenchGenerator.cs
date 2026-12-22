using Plans.Core.Results;
using G = Plans.Core.Plans.FileCabinetWorkbench.FileCabinetWorkbenchGeometry;

namespace Plans.Core.Plans.FileCabinetWorkbench;

/// <summary>
/// The workbench's parts, temporary steps and summary (EP-File-Cabinet-Workbench/ST-01 Req 7 to 13). The origin is the
/// back-left corner on the floor, X along the wall, Y up, Z out into the room; the left end trim starts at X 0.
/// </summary>
internal static class FileCabinetWorkbenchGenerator
{
    public const string DrawerSlide = "drawer";

    // The temporary steps (ST-01 Req 12).
    private const int BaseStep = 1, BoxStep = 2, CabinetStep = 3, TopStep = 4, CounterStep = 5, ShelfStep = 6, SawStep = 7;

    private static readonly string[] StepTitles =
    [
        "Build the base", "Fit the bottom and sides", "Slide in the cabinets", "Screw down the top",
        "Add the counter top", "Build the saw shelf", "Set the saw and vac",
    ];

    public static PlanResult Build(G g)
    {
        var parts = ShareNumbersOfIdenticalParts(CutParts(g));
        AddCabinets(parts, g);
        if (g.Saw)
        {
            AddSaw(parts, g);
            AddVac(parts, g);
        }

        return new PlanResult
        {
            Parts = parts,
            Slides = [new Slide(DrawerSlide, Axis.Z, 0.62m * g.CabinetDepth)],
            Steps =
            [
                .. StepTitles.Take(g.Saw ? SawStep : CounterStep).Select((title, i) => new AssemblyStep
                {
                    Number = i + 1,
                    TitleKey = title.ToLowerInvariant().Replace(' ', '-'),
                    Title = title,
                    PartNumbers = [.. parts.Where(p => p.Step == i + 1).Select(p => p.PartNumber).Distinct()],
                }),
            ],
            Summary = Summary(g),
        };
    }

    // ---- cut parts ------------------------------------------------------------------------------

    /// <summary>Every part that is cut, with each kind's own number (FC-D16); validation checks these same parts.</summary>
    public static List<Part> CutParts(G g)
    {
        var parts = new List<Part>();
        var (d, p, t2, r, bt, bw) = (g.BoxDepth, g.P, g.RailThickness, g.RailHeight, g.TrimThickness, g.TrimWidth);
        var (w, bT, n) = (g.BoxWidth, g.BaseTop, g.Cabinets);

        for (var u = 0; u < g.Units; u++)
        {
            var (unit, x0) = ($"u{u + 1}", g.UnitX(u));

            foreach (var (side, x, sign) in new[] { ("left", x0, -1), ("right", x0 + w - p, 1) })
                parts.Add(Sheet($"{unit}-side-{side}", "S-01", "Box side", g.Plywood.Id,
                    new(p, g.SideHeight, d), Axis.X, new(x, bT, 0), BoxStep, new(10 * sign, 2, 0)));

            parts.Add(Sheet($"{unit}-bottom", "B-01", "Box bottom", g.Plywood.Id,
                new(w - 2 * p, p, d), Axis.Y, new(x0 + p, bT, 0), BoxStep, new(0, 2, 0)));
            parts.Add(Sheet($"{unit}-top", "T-01", "Box top", g.Plywood.Id,
                new(w, p, d), Axis.Y, new(x0, g.SideTop, 0), TopStep, new(0, 10, 0)));

            foreach (var (face, z, explode) in new[] { ("front", d - G.StripDepth, 10), ("back", 0m, -10) })
                for (var k = 1; k < n; k++)
                    parts.Add(Sheet($"{unit}-strip-{face}-{k}", "P-01", "Strip between cabinets", g.Plywood.Id,
                        new(p, g.StripLength, G.StripDepth), Axis.X, new(x0 + g.StripOffset(k), bT + p, z), BoxStep, new(0, 0, explode)));

            parts.Add(Sheet($"{unit}-mdf", "MD-01", "MDF top", g.Mdf.Id,
                new(w, g.Tm, d), Axis.Y, new(x0, g.SideTop + p, 0), CounterStep, new(0, 15, 0)));

            // The laminate top and front trim: one piece, or two halves at finished length (FC-D54).
            var left = g.Split ? g.LeftHalf : g.TopLength;
            var right = g.TopLength - left;
            var pieces = g.Split
                ? new[] { (Suffix: "-1", Number: 1, Start: 0m, Length: left, Side: -1), (Suffix: "-2", Number: 2, Start: left, Length: right, Side: 1) }
                : [(Suffix: "", Number: 1, Start: 0m, Length: left, Side: 0)];

            foreach (var piece in pieces)
            {
                // Halves of one length are one part; the shorter right half gets its own number and letter.
                var other = piece.Number == 2 && right != left;
                var x = x0 - bt + piece.Start;
                var half = g.Split ? ", half" : "";

                parts.Add(Sheet($"{unit}-laminate{piece.Suffix}", other ? "LA-03" : "LA-01", $"Laminate top{half}", g.Laminate.Id,
                    new(piece.Length, g.Tl, d + bt), Axis.Y, new(x, g.MdfTopY, 0), CounterStep, new(4 * piece.Side, 18, 0)));

                // Mitered at its outer ends (a 45 degree bevel, long point at the front face); square where halves meet.
                var cuts = new List<Cut>();
                if (piece.Side <= 0) cuts.Add(Miter(SlotEdge.UMin, LongFace.Front));
                if (piece.Side >= 0) cuts.Add(Miter(SlotEdge.UMax, LongFace.Front));

                parts.Add(Board($"{unit}-trim-front{piece.Suffix}", other ? "N-04" : "N-01", $"Front trim{half}", g.Trim.Id,
                    piece.Length, bw, bt, new(x, g.MdfTopY - bw, d), new(PartDimension.Length, PartDimension.Width, PartDimension.Thickness),
                    CounterStep, new(4 * piece.Side, 13, 8), cuts));
            }

            foreach (var (side, x, sign, outer) in new[] { ("left", x0 - bt, -1, LongFace.Back), ("right", x0 + w, 1, LongFace.Front) })
                parts.Add(Board($"{unit}-trim-{side}", "N-03", "End trim", g.Trim.Id,
                    d + bt, bw, bt, new(x, g.MdfTopY - bw, 0), new(PartDimension.Thickness, PartDimension.Width, PartDimension.Length),
                    CounterStep, new(8 * sign, 13, 0), [Miter(SlotEdge.VMax, outer)]));

            foreach (var (face, z, explode) in new[] { ("back", 0m, -8), ("front", g.BaseDepth - t2, 8) })
                parts.Add(Board($"{unit}-rail-{face}", "R-01", "Base rail", g.Stud.Id,
                    w, r, t2, new(x0, bT - r, z), new(PartDimension.Length, PartDimension.Width, PartDimension.Thickness),
                    BaseStep, new(0, -3, explode)));

            for (var k = 0; k <= n; k++)
            {
                var name = k == 0 ? "left" : k == n ? "right" : $"{k}";
                parts.Add(Board($"{unit}-cross-{name}", "X-01", "Cross piece", g.Stud.Id,
                    g.BaseDepth - 2 * t2, r, t2, new(x0 + g.CrossOffset(k), bT - r, t2),
                    new(PartDimension.Thickness, PartDimension.Width, PartDimension.Length), BaseStep, new(0, -3, 0)));
            }

            // Feet stand up inside the frame's corners; a box over 6 ft gets a middle pair (FC-D40, FC-D52). None when the frame is on the floor.
            if (bT <= r)
                continue;

            var feet = new List<(string Name, decimal X)> { ("left", x0 + t2), ("right", x0 + w - t2 - g.FootSize) };
            if (w > 72)
                feet.Insert(1, ("mid", x0 + g.CrossOffset(n / 2) + t2));

            foreach (var (side, x) in feet)
                foreach (var (face, z) in new[] { ("back", t2), ("front", g.BaseDepth - t2 - g.FootSize) })
                    parts.Add(Board($"{unit}-foot-{side}-{face}", "F-01", "Foot", g.Post.Id,
                        bT, g.FootSize, g.Post.ActualThickness, new(x, 0, z),
                        new(PartDimension.Width, PartDimension.Length, PartDimension.Thickness), BaseStep, new(0, -6, 0)));
        }

        if (g.Saw)
            AddStation(parts, g);

        return parts;
    }

    private static void AddStation(List<Part> parts, G g)
    {
        var (d, t2, r, bt, bw) = (g.BoxDepth, g.RailThickness, g.RailHeight, g.TrimThickness, g.TrimWidth);
        var xa = bt + g.BoxWidth;
        var xb = xa + g.StationWidth;
        var sh = g.ShelfBottom;

        foreach (var (side, x, sign) in new[] { ("left", xa, -1), ("right", xb - t2, 1) })
            parts.Add(Board($"station-cleat-{side}", "C-01", "Saw shelf cleat", g.Stud.Id,
                d, r, t2, new(x, sh - r, 0), new(PartDimension.Thickness, PartDimension.Width, PartDimension.Length),
                ShelfStep, new(4 * sign, 0, 0)));

        parts.Add(Sheet("station-shelf", "L-01", "Saw shelf", g.Mdf.Id,
            new(g.StationWidth, g.Tm, d), Axis.Y, new(xa, sh, 0), ShelfStep, new(0, 8, 0)));
        parts.Add(Sheet("station-laminate", "LA-02", "Saw shelf laminate", g.Laminate.Id,
            new(g.StationWidth, g.Tl, d + bt), Axis.Y, new(xa, sh + g.Tm, 0), ShelfStep, new(0, 12, 0)));
        parts.Add(Board("station-band", "N-02", "Saw shelf band", g.Trim.Id,
            g.StationWidth, bw, bt, new(xa, sh + g.Tm - bw, d), new(PartDimension.Length, PartDimension.Width, PartDimension.Thickness),
            ShelfStep, new(0, 10, 8)));
    }

    private static Bevel Miter(SlotEdge edge, LongFace longFace) => new(edge, Slope.FromRiseRun(1m, 1m), longFace);

    private static Part Board(
        string id, string number, string name, string stock, decimal length, decimal width, decimal thickness,
        Vec3 min, Orientation orientation, int step, Vec3 explode, IReadOnlyList<Cut>? cuts = null) => new()
    {
        Id = id, PartNumber = number, Name = name, Role = PartRole.Cut, Stock = stock,
        Length = length, Width = width, Thickness = thickness, Min = min, Orientation = orientation, Cuts = cuts ?? [],
        Appearance = Appearance.Lumber, Assemble = AssembleStyle.Drop, Step = step, Explode = explode,
    };

    /// <summary>A sheet part from its world size and thickness axis: its length is the longer face side (FC-D18).</summary>
    private static Part Sheet(
        string id, string number, string name, string stock, Vec3 size, Axis thickness, Vec3 min, int step, Vec3 explode)
    {
        var face = Enum.GetValues<Axis>().Where(a => a != thickness).OrderByDescending(size.Along).ToArray();
        PartDimension On(Axis axis) =>
            axis == thickness ? PartDimension.Thickness : axis == face[0] ? PartDimension.Length : PartDimension.Width;

        return Board(id, number, name, stock, size.Along(face[0]), size.Along(face[1]), size.Along(thickness),
            min, new(On(Axis.X), On(Axis.Y), On(Axis.Z)), step, explode) with { Appearance = Appearance.Sheet };
    }

    /// <summary>
    /// A size can make two kinds the same piece (a 2-cabinet box top as wide as a side is tall): the later letter takes
    /// the earlier one's number (FC-D16). Only square-cut parts can coincide; the mitered trims share numbers up front.
    /// </summary>
    private static List<Part> ShareNumbersOfIdenticalParts(List<Part> parts)
    {
        var letters = FileCabinetWorkbenchV1.Letters;
        var first = new Dictionary<(string, decimal, decimal, decimal), string>();
        var numbers = new Dictionary<string, string>();

        foreach (var part in parts.Where(p => p.Cuts.Count == 0).OrderBy(p => letters[p.PartNumber], StringComparer.Ordinal))
        {
            var kind = (part.Stock, part.Length, part.Width, part.Thickness);
            first.TryAdd(kind, part.PartNumber);
            numbers[part.PartNumber] = first[kind];
        }

        return [.. parts.Select(p => numbers.TryGetValue(p.PartNumber, out var number) ? p with { PartNumber = number } : p)];
    }

    // ---- reference parts (ST-01 Req 8) ----------------------------------------------------------

    private static void AddCabinets(List<Part> parts, G g)
    {
        var (cw, cd, ch) = (g.CabinetWidth, g.CabinetDepth, g.CabinetHeight);
        decimal[] frontHeights = [5.75m, 5.75m, ch - 2m - 11.5m - 0.5m];
        var pullWidth = Math.Min(5m, 0.34m * cw);

        for (var u = 0; u < g.Units; u++)
        {
            for (var j = 0; j < g.Cabinets; j++)
            {
                var group = $"u{u + 1}-cabinet-{j + 1}";
                var at = new Vec3(
                    g.UnitX(u) + g.P + j * (g.SlotWidth + g.P) + G.Clearance, g.BaseTop + g.P, g.BoxDepth - cd);
                var opens = u == 0 && j == 0;

                void Add(string suffix, Vec3 offset, Vec3 size, bool slides = false, Appearance look = Appearance.ReferenceBody, Axis? round = null) =>
                    parts.Add(Reference(group, suffix, "Q-01", "File cabinet", "file-cabinet",
                        new(at.X + offset.X, at.Y + offset.Y, at.Z + offset.Z), size, CabinetStep, new(0, 0, 0), look,
                        AssembleStyle.SlideIn, round) with { MovesWith = slides && opens ? DrawerSlide : null });

                Add("body", new(0, 0, 0), new(cw, ch, cd - 0.15m));

                var top = ch - 1.25m;
                for (var f = 0; f < frontHeights.Length; f++)
                {
                    var fileDrawer = f == frontHeights.Length - 1;
                    var bottom = top - frontHeights[f];
                    Add($"front-{f + 1}", new(0.4m, bottom, cd - 0.15m), new(cw - 0.8m, frontHeights[f], 0.15m), fileDrawer);
                    Add($"pull-{f + 1}", new((cw - pullWidth) / 2, top - 1.05m - 0.55m, cd), new(pullWidth, 0.55m, 0.6m),
                        fileDrawer, Appearance.ReferenceAccent);
                    top = bottom - 0.25m;
                }

                Add("lock", new(cw - 2.1m, ch - 1.25m, cd - 0.15m), new(0.75m, 0.75m, 0.35m),
                    look: Appearance.ReferenceAccent, round: Axis.Z);

                // Every cabinet carries the file drawer's box, so all are one part number (FC-D33).
                var fileBottom = ch - 1.25m - frontHeights[0] - frontHeights[1] - 2 * 0.25m - frontHeights[2];
                Add("drawer", new(0.9m, fileBottom + 0.6m, 1.5m), new(cw - 1.8m, frontHeights[2] - 1.6m, cd - 1.65m), slides: true);
            }
        }
    }

    private static void AddSaw(List<Part> parts, G g)
    {
        var xa = g.TrimThickness + g.BoxWidth;
        var cx = xa + g.StationWidth / 2;
        var zs = Math.Max(0m, g.BoxDepth - 18.5m);      // never behind the build (FC-D33)
        var zc = zs + 10m;
        var (ss, sd, lift) = (g.ShelfSurface, g.SawDrop, g.SawDrop - 3.75m);

        // Orange (ReferenceAccent) on what a maker colors: the motor, arm and guard (FC-D42).
        void Add(string suffix, Vec3 min, Vec3 size, bool orange = false, Axis? round = null) =>
            parts.Add(Reference("saw", suffix, "M-01", "Miter saw", "miter-saw", min, size, SawStep, new(0, 10, 0),
                orange ? Appearance.ReferenceAccent : Appearance.ReferenceBody, AssembleStyle.Drop, round));

        Add("base", new(cx - 10, ss, zs), new(20, sd - 0.5m, 17));
        Add("table", new(cx - 6.5m, ss + sd - 0.5m, zc - 6.5m), new(13, 0.5m, 13), round: Axis.Y);
        Add("fence", new(xa - 6, g.CounterHeight, zc - 7.75m), new(g.StationWidth + 12, 3.25m, 0.75m));
        Add("post", new(cx - 1.75m, ss + 3.25m + lift, zs), new(3.5m, 12, 2.25m));
        Add("arm", new(cx - 1.25m, ss + 13.25m + lift, zs + 2.25m), new(2.5m, 2, 9.5m), orange: true);
        Add("blade", new(cx - 0.06m, ss + 4.5m + lift, zs + 6.25m), new(0.12m, 10, 10), round: Axis.X);
        Add("guard", new(cx - 1.25m, ss + 8.25m + lift, zs + 5.75m), new(2.5m, 5.5m, 5.5m), orange: true, round: Axis.X);
        Add("motor", new(cx + 1.25m, ss + 11.5m + lift, zs + 4.25m), new(4.5m, 4, 4), orange: true, round: Axis.X);
        Add("handle", new(cx - 1, ss + 15.25m + lift, zs + 8.5m), new(2, 3, 1.5m));
    }

    private static void AddVac(List<Part> parts, G g)
    {
        var cx = g.TrimThickness + g.BoxWidth + g.StationWidth / 2;
        var zc = g.BoxDepth / 2 + 1;

        void Add(string suffix, Vec3 min, Vec3 size, bool orange = false, Axis? round = null) =>
            parts.Add(Reference("vac", suffix, "V-01", "Shop vac", "shop-vac", min, size, SawStep, new(0, 0, 14),
                orange ? Appearance.ReferenceAccent : Appearance.ReferenceBody, AssembleStyle.SlideIn, round));

        Add("drum", new(cx - 7.5m, 0, zc - 7.5m), new(15, 17, 15), orange: true, round: Axis.Y);
        Add("head", new(cx - 7.75m, 17, zc - 7.75m), new(15.5m, 5.5m, 15.5m), round: Axis.Y);
        Add("handle", new(cx - 3, 22.5m, zc - 0.75m), new(6, 1.5m, 1.5m));
    }

    /// <summary>One box or cylinder of a reference object. A cylinder's length runs along <paramref name="round"/> (CR-30).</summary>
    private static Part Reference(
        string group, string suffix, string number, string name, string stock, Vec3 min, Vec3 size, int step, Vec3 explode,
        Appearance appearance, AssembleStyle assemble, Axis? round)
    {
        var along = round ?? Axis.X;
        var across = Enum.GetValues<Axis>().Where(a => a != along).ToArray();
        PartDimension On(Axis axis) =>
            axis == along ? PartDimension.Length : axis == across[0] ? PartDimension.Thickness : PartDimension.Width;

        return new Part
        {
            Id = $"{group}-{suffix}", PartNumber = number, Name = name, Role = PartRole.Reference, Stock = stock, Group = group,
            Length = size.Along(along), Thickness = size.Along(across[0]), Width = size.Along(across[1]),
            Min = min, Orientation = new(On(Axis.X), On(Axis.Y), On(Axis.Z)),
            Shape = round is null ? PartShape.Box : PartShape.Cylinder,
            Appearance = appearance, Assemble = assemble, Step = step, Explode = explode,
        };
    }

    // ---- summary --------------------------------------------------------------------------------

    private static List<SummaryValue> Summary(G g)
    {
        var summary = new List<SummaryValue>
        {
            new SingleSummaryValue("overallLength", "Long", true, g.OverallLength, SummaryUnit.Inches),
            new SingleSummaryValue("cabinetCount", "Cabinets", true, g.Units * g.Cabinets, SummaryUnit.Count) { ShowInHolds = true },
            // Heights round up to the 1/16; the model stays exact (FC-D51).
            new SingleSummaryValue("counterHeight", "High", false, G.RoundUpForDisplay(g.CounterHeight), SummaryUnit.Inches),
            new SingleSummaryValue("overallDepth", "Deep", false, g.OverallDepth, SummaryUnit.Inches),
            new SingleSummaryValue("unitWidth", "Each box", false, g.BoxWidth, SummaryUnit.Inches),
        };

        if (g.Saw)
            summary.Add(new SingleSummaryValue("sawShelfSurface", "Saw shelf", false, G.RoundUpForDisplay(g.ShelfSurface), SummaryUnit.Inches));

        return summary;
    }
}
