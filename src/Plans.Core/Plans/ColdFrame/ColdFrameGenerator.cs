using System.Globalization;
using Plans.Core.Results;
using Plans.Core.Units;
using G = Plans.Core.Plans.ColdFrame.ColdFrameGeometry;

namespace Plans.Core.Plans.ColdFrame;

/// <summary>
/// The cold frame's parts, pivots, summary and step titles (EP-Cold-Frame/ST-01). The origin is on the ground at the
/// back-left outside corner, X along the frame, Y up, Z from the back to the front.
/// </summary>
internal static class ColdFrameGenerator
{
    private const decimal FoamWidth = 0.375m, FoamThickness = 0.25m;
    private const decimal ClosureDepth = 0.875m;
    private const decimal HingeGauge = 0.08m;

    // FR-D16 orientations, by what runs along X, Y and Z.
    private static readonly Orientation AlongX = new(PartDimension.Length, PartDimension.Width, PartDimension.Thickness);
    private static readonly Orientation FlatAlongX = new(PartDimension.Length, PartDimension.Thickness, PartDimension.Width);
    private static readonly Orientation FlatAlongZ = new(PartDimension.Width, PartDimension.Thickness, PartDimension.Length);
    private static readonly Orientation Upright = new(PartDimension.Width, PartDimension.Length, PartDimension.Thickness);
    private static readonly Orientation OnEdgeAlongZ = new(PartDimension.Thickness, PartDimension.Width, PartDimension.Length);

    /// <summary>FR-D22. <c>Rafters</c> steps are left out of a one-lid build and the rest renumber.</summary>
    private static readonly (int At, string Key, string Title, bool Rafters)[] Steps =
    [
        (1, "pick-spot", "Pick and level the spot", false),
        (2, "cut-posts", "Cut the posts", false),
        (3, "cut-walls", "Cut the front and back boards", false),
        (4, "cut-sides", "Cut the side boards", false),
        (5, "cut-rafters", "Cut the rafters", true),
        (6, "cut-lid-frames", "Cut the lid frames", false),
        (7, "cut-panels", "Cut the roof panels", false),
        (8, "cut-pulls-props", "Cut the pulls and prop sticks", false),
        (9, "build-back", "Build the back wall", false),
        (10, "build-front", "Build the front wall", false),
        (11, "join-sides", "Join the sides", false),
        (12, "fit-rafters", "Fit the rafters", true),
        (13, "check-slope", "Check the slope", false),
        (14, "level-box", "Level the box", false),
        (15, "seal-edges", "Seal the top edges", false),
        (16, "build-lid-frames", "Build the lid frames", false),
        (17, "fit-closures", "Fit the closure strips", false),
        (18, "fasten-panels", "Fasten the roof panels", false),
        (19, "hang-lids", "Hang the lids", false),
        (20, "fill-prop", "Fill the bed and prop the lids", false),
    ];

    public static PlanResult Build(G g)
    {
        var parts = new List<Part>();
        AddBox(parts, g);
        var pivots = new List<Pivot>();
        for (var i = 1; i <= g.Lids; i++)
        {
            AddLid(parts, g, i);
            pivots.Add(new Pivot($"lid-{i}", Axis.X, new(0, g.HingeY, 0), -(60 + g.SlopeDegrees)));
        }

        AddFoam(parts, g);
        parts.Add(new Part
        {
            Id = "soil", PartNumber = "C-01", Name = "Garden soil", Role = PartRole.Context, Stock = "soil",
            Length = g.Width - 2 * g.Wall, Thickness = g.BedTop - 1, Width = g.Depth - 2 * g.Wall,
            Min = new(g.Wall, 0, g.Wall), Orientation = FlatAlongX, Appearance = Appearance.Wall,
            Assemble = AssembleStyle.Grow, Explode = new(0, -4, 0), Step = null,   // context parts have no step (CR-30)
        });

        var used = Steps.Where(s => g.Lids > 1 || !s.Rafters).ToList();
        var numberOf = used.Select((s, i) => (s.At, Number: i + 1)).ToDictionary(s => s.At, s => s.Number);
        var ordered = parts.Select(p => p.Step is { } at ? p with { Step = numberOf[at] } : p)
            .OrderBy(p => p.Step ?? int.MaxValue).ThenBy(p => p.Id, StringComparer.Ordinal)
            .ToList();

        return new PlanResult
        {
            Parts = ordered,
            Pivots = pivots,
            Steps = [.. used.Select((s, i) => new AssemblyStep
            {
                Number = i + 1, TitleKey = s.Key, Title = s.Title,
                PartNumbers = [.. ordered.Where(p => p.Step == i + 1).Select(p => p.PartNumber).Distinct()],
            })],
            Summary = Summary(g),
            Glance = Glance(g),
        };
    }

    // ---- the box (FR-D3 to FR-D6) ---------------------------------------------------------------

    private static void AddBox(List<Part> parts, G g)
    {
        var (w, d, t, p, b) = (g.Width, g.Depth, g.Wall, g.Post, g.Course);
        var q = g.Beam.ActualWidth;
        var frontZ = d - t - p;

        foreach (var (side, x) in new[] { ("left", t), ("right", w - t - p) })
        {
            parts.Add(Cut($"post-back-{side}", "P-01", "Back corner post", g.Square.Id,
                g.SlopeY(t + p), p, p, new(x, 0, t), Upright, 9, new(0, 0, -10)));
            parts.Add(Cut($"post-front-{side}", "P-02", "Front corner post", g.Square.Id,
                g.FrontHeight, p, p, new(x, 0, frontZ), Upright, 10, new(0, 0, 10)));
        }

        // A sloped 2x's plumb depth, and the bevel that matches the slope.
        var plumb = g.Beam.ActualThickness / g.Cos;
        var bevel = Slope.FromRiseRun(g.Tan, 1);
        for (var j = 1; j < g.Lids; j++)
        {
            var x = g.JointCentre(j) - q / 2;
            foreach (var (face, number, name, z, step, explode) in new[]
            {
                ("back", "P-03", "Back joint post", t, 9, -10),
                ("front", "P-04", "Front joint post", frontZ, 10, 10),
            })
            {
                parts.Add(Cut($"post-joint-{face}-{j}", number, name, g.Beam.Id,
                    g.SlopeY(z) - plumb, q, g.Beam.ActualThickness, new(x, 0, z), Upright, step, new(0, 0, explode),
                    [new Bevel(SlotEdge.VMax, bevel, LongFace.Back)]));
            }

            // Plumb ends: the long point is on the top face at the back and the bottom face at the front.
            var rafter = Cut($"rafter-{j}", "R-01", "Rafter", g.Beam.Id,
                (d - 2 * t) / g.Cos + g.Beam.ActualThickness * g.Tan, q, g.Beam.ActualThickness, default, FlatAlongZ, 12,
                new(0, 8, 0),
                [new Bevel(SlotEdge.VMin, bevel, LongFace.Front), new Bevel(SlotEdge.VMax, bevel, LongFace.Back)])
                with { Rotation = Turn(g, PartDimension.Width) };
            parts.Add(CentredAt(rafter, new(g.JointCentre(j), g.SlopeY(d / 2) - plumb / 2, d / 2)));
        }

        var boardLength = g.Board.LengthsAvailable.Max();
        for (var c = 1; c <= g.BackCourses; c++)
        {
            var y = b * (c - 1);
            Course("back", "B-01", "Back board", c, 0, w, g.Splice is null ? null : boardLength, new(0, y, 0), 9, -16);
            if (c <= G.FrontCourses)
            {
                Course("front", "F-01", "Front board", c, t, w - t, g.Splice is null ? null : boardLength - t,
                    new(t, y, d - t), 10, 16);
            }
        }

        for (var c = 1; c <= g.BackCourses; c++)
        {
            var j = c - G.FrontCourses;   // 1 … k above the front; those are cut to the slope
            var length = j <= 1 ? g.SideLength : g.CourseRun * (g.Rise - j + 1);
            var (number, name) = j <= 0 ? ("S-01", "Side board")
                : ($"S-0{j + 1}", j == g.Rise ? "Side board, top" : "Side board, cut to slope");

            // The face is (u up, v along): the front top corner comes off, one course run long and the full width high.
            IReadOnlyList<Cut> cuts = j <= 0 ? [] : [new Clip(ClipCorner.UMaxVMax, b, j == g.Rise ? length : g.CourseRun)];

            foreach (var (side, x, sign) in new[] { ("left", 0m, -1), ("right", w - t, 1) })
                parts.Add(Cut($"side-{side}-{c}", number, name, g.Board.Id,
                    length, b, t, new(x, b * (c - 1), t), OnEdgeAlongZ, 11, new(14 * sign, 0, 0), cuts));
        }

        void Course(string wall, string number, string name, int c, decimal from, decimal to, decimal? splice,
            Vec3 min, int step, int explode)
        {
            var end = splice ?? to;
            parts.Add(Cut($"{wall}-{c}-1", number, name, g.Board.Id, end - from, b, t, min, AlongX, step, new(0, 0, explode)));
            if (splice is not null)
                parts.Add(Cut($"{wall}-{c}-2", "W-01", "Short wall board", g.Board.Id,
                    to - end, b, t, min with { X = end }, AlongX, step, new(0, 0, explode)));
        }
    }

    // ---- the lids (FR-D7 to FR-D9) --------------------------------------------------------------

    /// <summary>One lid, placed as if laid flat on the hinge line and then turned down the slope (FR-D10).</summary>
    private static void AddLid(List<Part> parts, G g, int i)
    {
        var (p, w, ls, hinge) = (g.Post, g.LidWidth, g.LidLength, g.HingeY);
        var x0 = g.LidX(i);
        var lid = $"lid-{i}";
        var top = hinge + p;
        var up = new Vec3(0, 14, 0);

        foreach (var (end, z) in new[] { ("back", 0m), ("front", ls - p) })
        {
            Turned(Cut($"{lid}-rail-{end}", "L-01", "Lid end rail", g.Square.Id, w, p, p, new(x0, hinge, z), AlongX, 16, up),
                PartDimension.Length);
        }

        var stiles = new[] { x0, x0 + w / 2 - p / 2, x0 + w - p };
        for (var j = 0; j < stiles.Length; j++)
        {
            Turned(Cut($"{lid}-stile-{j + 1}", "L-02", "Lid stile", g.Square.Id, ls - 2 * p, p, p,
                new(stiles[j], hinge, p), FlatAlongZ, 16, up), PartDimension.Width);
        }

        var purlin = (w - 3 * p) / 2;
        var purlins = new[] { x0 + p, x0 + w / 2 + p / 2 };
        for (var j = 0; j < purlins.Length; j++)
        {
            Turned(Cut($"{lid}-purlin-{j + 1}", "L-03", "Lid middle rail", g.Square.Id, purlin, p, p,
                new(purlins[j], hinge, ls / 2 - p / 2), AlongX, 16, up), PartDimension.Length);
        }

        // Two panel pieces side by side, overlapped by two ribs and centred on the frame (FR-D8).
        var (pw, rib) = (g.Panel.ActualWidth, g.Panel.ActualThickness);
        var xa = x0 + (w - g.PanelCover) / 2;
        for (var j = 1; j <= 2; j++)
        {
            Turned(Cut($"{lid}-panel-{j}", "G-01", "Roof panel", g.Panel.Id, ls, pw, rib,
                new(xa + (j - 1) * (g.PanelCover - pw), top, 0), FlatAlongZ, 18, new(0, j == 1 ? 24 : 27, 0))
                with { Appearance = Appearance.Clear }, PartDimension.Width);
        }

        foreach (var (end, z) in new[] { ("back", 0m), ("front", ls - p) })
        {
            Turned(Hardware($"{lid}-closure-{end}", "H-03", "Closure strip", "closure-strip", g.PanelCover, rib, ClosureDepth,
                new(xa, top, z + (p - ClosureDepth) / 2), AlongX, 17, new(0, 18, 0), Appearance.Sheet), PartDimension.Length);
        }

        const decimal pull = 6m;
        Turned(Cut($"{lid}-pull", "K-01", "Lid pull", g.Slat.Id, pull, g.Slat.ActualWidth, g.Slat.ActualThickness,
            new(x0 + (w - pull) / 2, hinge, ls), AlongX, 19, up), PartDimension.Length);

        const decimal prop = 16m;
        parts.Add(Cut($"{lid}-prop", "K-02", "Prop stick", g.Slat.Id, prop, g.Slat.ActualWidth, g.Slat.ActualThickness,
            new(x0 + w / 2 - prop / 2, g.BedTop - 1, g.Depth - g.Wall - g.Slat.ActualThickness), AlongX, 20, new(0, 4, 12),
            [.. new[] { 5m, 9m, 13m }.Select(at => new Slot(SlotEdge.VMax, at, 1m, 0.75m))]));

        var strapFoot = g.BackHeight - 4;
        for (var h = 1; h <= 2; h++)
        {
            var centre = h == 1 ? x0 + 4 : x0 + w - 4;
            var group = $"{lid}-hinge-{h}";
            parts.Add(Hardware($"{group}-strap", "H-01", "T-hinge", "strap-hinge", hinge - strapFoot, 1m, HingeGauge,
                new(centre - 0.5m, strapFoot, -HingeGauge), Upright, 19, new(0, 0, -6), Appearance.Metal) with { Group = group });

            // Flush with the rail's top, so the leaf swings clear above the hinge line.
            Turned(Hardware($"{group}-tee", "H-01", "T-hinge", "strap-hinge", 3m, 1.25m, HingeGauge,
                new(centre - 1.5m, top - 1.25m, -HingeGauge), AlongX, 19, up, Appearance.Metal) with { Group = group },
                PartDimension.Length);
        }

        // flat.Min is where the part lies before the lid turns about X through (0, H, 0).
        void Turned(Part flat, PartDimension about)
        {
            var turn = Turn(g, about);
            var (cos, sin) = turn.CosSin();
            var y = flat.Min.Y + flat.Size.Y / 2 - hinge;
            var z = flat.Min.Z + flat.Size.Z / 2;
            var centre = new Vec3(flat.Min.X + flat.Size.X / 2, hinge + y * cos - z * sin, y * sin + z * cos);
            parts.Add(CentredAt(flat with { Rotation = turn, MovesWith = lid }, centre));
        }
    }

    // ---- weatherstrip (FR-D11) ------------------------------------------------------------------

    private static void AddFoam(List<Part> parts, G g)
    {
        var (w, d, t) = (g.Width, g.Depth, g.Wall);
        parts.Add(Foam("foam-front", w - 2 * t, new(t, g.FrontHeight, d - t + (t - FoamWidth) / 2), FlatAlongX, new(0, 4, 16)));

        foreach (var (side, x, sign) in new[] { ("left", t / 2, -1), ("right", w - t / 2, 1) })
            Sloped($"foam-{side}", x, (t + d) / 2, d - t, new(14 * sign, 4, 0));

        for (var j = 1; j < g.Lids; j++)
            Sloped($"foam-rafter-{j}", g.JointCentre(j), d / 2, d - 2 * t, new(0, 12, 0));

        // A strip lying on a sloped top edge: its underside's middle is on the slope line at z.
        void Sloped(string id, decimal x, decimal z, decimal run, Vec3 explode) =>
            parts.Add(CentredAt(
                Foam(id, run / g.Cos, default, FlatAlongZ, explode) with { Rotation = Turn(g, PartDimension.Width) },
                new(x, g.SlopeY(z) + FoamThickness / 2 * g.Cos, z + FoamThickness / 2 * g.Sin)));

        Part Foam(string id, decimal length, Vec3 min, Orientation orientation, Vec3 explode) =>
            Hardware(id, "H-02", "Foam weatherstrip", "foam-weatherstrip", length, FoamWidth, FoamThickness,
                min, orientation, 15, explode, Appearance.ReferenceBody) with { Group = "foam" };
    }

    // ---- helpers --------------------------------------------------------------------------------

    /// <summary>
    /// Down the slope, front end lower: a positive rise for every part here, since each turn goes from up (+Y)
    /// toward the front (+Z) in its orientation.
    /// </summary>
    private static InPlaneRotation Turn(G g, PartDimension about) => new(g.Cos, g.Sin, about);

    private static Part CentredAt(Part part, Vec3 centre) => part with
    {
        Min = new(centre.X - part.Size.X / 2, centre.Y - part.Size.Y / 2, centre.Z - part.Size.Z / 2),
    };

    private static Part Cut(
        string id, string number, string name, string stock, decimal length, decimal width, decimal thickness,
        Vec3 min, Orientation orientation, int step, Vec3 explode, IReadOnlyList<Cut>? cuts = null) => new()
    {
        Id = id, PartNumber = number, Name = name, Role = PartRole.Cut, Stock = stock,
        Length = length, Width = width, Thickness = thickness, Min = min, Orientation = orientation, Cuts = cuts ?? [],
        Appearance = Appearance.Lumber, Assemble = AssembleStyle.Drop, Explode = explode, Step = step,
    };

    private static Part Hardware(
        string id, string number, string name, string stock, decimal length, decimal width, decimal thickness,
        Vec3 min, Orientation orientation, int step, Vec3 explode, Appearance appearance) =>
        Cut(id, number, name, stock, length, width, thickness, min, orientation, step, explode)
            with { Role = PartRole.Hardware, Appearance = appearance };

    // ---- summary (FR-D18) -----------------------------------------------------------------------

    private static List<SummaryValue> Summary(G g)
    {
        static SingleSummaryValue Value(string key, string label, decimal value, SummaryUnit unit, bool headline = false) =>
            new(key, label, headline, value, unit);

        var soil = (g.Width - 2 * g.Wall) * (g.BedTop - 1) * (g.Depth - 2 * g.Wall) / 1728;
        return
        [
            Value("overallLength", "Long", g.Width, SummaryUnit.Inches, headline: true),
            Value("overallDepth", "Deep", g.Depth, SummaryUnit.Inches, headline: true),
            Value("bedDepth", "Bed", g.BedTop, SummaryUnit.Inches),
            Value("frontHeight", "Front", g.FrontHeight, SummaryUnit.Inches),
            Value("backHeight", "Back", g.BackHeight, SummaryUnit.Inches),
            Value("lidCount", "Lids", g.Lids, SummaryUnit.Count),
            Value("lidWidth", "Lid width", g.LidWidth, SummaryUnit.Inches),
            Value("slopeDegrees", "Slope", Tenth(g.SlopeDegrees), SummaryUnit.Degrees),
            Value("panelLength", "Roof panels", g.PanelLength / 12, SummaryUnit.Feet),
            Value("soilCubicFeet", "Soil", Tenth(soil), SummaryUnit.CubicFeet),
            Value("boardLength", "Boards", g.Board.LengthsAvailable.Max() / 12, SummaryUnit.Feet),
        ];
    }

    private static IReadOnlyList<GlanceFact> Glance(G g)
    {
        static string In(decimal inches) => InchFormatter.Format(inches)[..^1];   // [..^1]: FR-D18 writes no inch marks

        return
        [
            new("size", $"{In(g.Width)} x {In(g.Depth)}"),
            new("height", $"{In(g.FrontHeight)} front, {In(g.BackHeight)} back"),
            new("bed", $"{In(g.BedTop)} deep"),
            new("lids", string.Create(CultureInfo.InvariantCulture,
                $"{g.Lids} x {In(g.LidWidth)} wide, {Tenth(g.SlopeDegrees):0.#} degree slope")),
            new("roof", $"{In(g.Panel.ActualWidth)} in corrugated polycarbonate panels"),
        ];
    }

    private static decimal Tenth(decimal value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);
}
