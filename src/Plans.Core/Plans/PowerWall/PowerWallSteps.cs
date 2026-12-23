using Plans.Core.Inputs;
using Plans.Core.Layout;
using Plans.Core.Results;
using Plans.Core.Units;
using G = Plans.Core.Plans.PowerWall.PowerWallGeometry;

namespace Plans.Core.Plans.PowerWall;

/// <summary>
/// The power wall's 18 steps in six phases, with their words and fasteners (EP-Power-Wall/ST-02). Every build has all
/// of them. The hardware totals come from the steps' counts, so a caption and the list can't disagree.
/// </summary>
internal static class PowerWallSteps
{
    private const string Glue = "wood-glue", LongScrew = "wood-screw-1-5-8in", ShortScrew = "wood-screw-1-1-4in",
        WallScrew = "wall-screw";

    /// <summary>PW-D47: the cleat steps view the back.</summary>
    private static readonly Vec3 Back = new(0.8m, 0.45m, -0.75m), Laid = new(0.05m, 1m, 0.55m),
        Bevel = new(-0.75m, 0.55m, 0.6m), Slots = new(0.12m, 1m, 0.75m), Sides = new(-0.95m, 0.4m, 0.75m);

    public static (List<AssemblyStep> Steps, List<HardwareItem> Hardware) Build(
        G g, IReadOnlyList<Part> parts, string spacing)
    {
        var (t, iw, dv, s, h, y0) = (g.T, g.InnerWidth, g.ShelfDepth, g.ChargerShelfLength, g.Height, G.BottomHeight);
        var studs = g.Studs.Count;
        static string F(decimal inches) => InchFormatter.Format(inches);
        static int PerJoint(decimal length) => Math.Max(2, (int)decimal.Ceiling(length / 6) + 1);
        static string List(IReadOnlyList<string> items) =>
            items.Count < 2 ? string.Concat(items) : $"{string.Join(", ", items.SkipLast(1))} and {items[^1]}";

        // ---- the strips, from the same layout the sheet drawing uses (PW-D45) ----
        var sheets = SheetLayouter.Build(g.Plywood,
            parts.Where(p => p.Role == PartRole.Cut && p.Stock == PowerWallV1.PlywoodStock)
                .Select(p => p with { Letter = PowerWallV1.Letters[p.PartNumber] }),
            crosscutFirst: true);
        var strips = sheets.Sheets.SelectMany(sheet => sheet.Strips).ToList();
        var widths = List([.. strips.Select(strip => F(strip.Width))]);
        var half = sheets.CutFirst == SheetCutDirection.Across && sheets.Sheets.Count == 1
            && strips.Sum(strip => strip.Width + BoardLayouter.Kerf) <= 48;
        // The half sheet sentence would be a fourth, so the second and third join.
        var rip = "Lay the plywood across a few 2x4s, good face down. "
            + (sheets.CutFirst == SheetCutDirection.Across
                ? (sheets.Sheets.Count == 1
                    ? $"Starting at one end, cut the sheet across its 4 ft width into {strips.Count} strips: {widths}"
                    : $"Starting at one end, cut the sheets across their 4 ft width into {strips.Count} strips, one sheet at a time: {widths}")
                : $"Cut along the 8 ft length into these strips, one sheet at a time: {widths}")
            + (half ? "; measure" : ". Measure") + " each from the fresh edge and saw on the waste side of your line."
            + (half ? " It all fits on a half sheet." : "");
        // Ripped along the 8 ft first, a narrower part can share a wider strip, so its own width is named.
        var narrower = strips.Any(strip => strip.Parts.Any(p => p.Width != strip.Width));
        var crosscuts = string.Join("; ", strips.Select(strip => $"{F(strip.Width)} strip: " + string.Join(", ",
            strip.Parts.GroupBy(p => (p.Length, p.Width)).Select(same =>
                $"{string.Join(" ", same.Select(p => p.Letter))} {F(same.Key.Length)}"
                + (same.Key.Width == strip.Width ? "" : $" ripped to {F(same.Key.Width)}")))));

        // A rack with many strips has no room left in the caption for where the slots come.
        var cutToLength = $"Cut each strip square to length and pencil each part's letter on it. {crosscuts}.";
        const string slotsLater = " The bottom (A) gets its slots in steps 6 and 7.";
        if (cutToLength.Length + slotsLater.Length <= 300)
            cutToLength += slotsLater;

        // ---- screws, per joint and per step (PW-D46) ----
        var (depthJoint, shelfJoint, sideJoint, across) = (PerJoint(dv), PerJoint(s), PerJoint(h), PerJoint(iw));
        var (bottomScrews, shelfScrews, topScrews, backerScrews) =
            (2 * depthJoint, 2 * shelfJoint, 2 * depthJoint, 2 * sideJoint + 3 * across);

        // ---- words ----
        // The sides' marks, up from their bottom edge: the turned shelf's underside at the back and front edges.
        var backMark = g.ChargerShelfBackBottom - y0 + t * G.ShelfRise / G.ShelfRun;
        var frontMark = g.ChargerShelfBackBottom - y0 - (g.Depth - t) * G.ShelfRise / G.ShelfRun;
        var topMark = g.TopShelfUnderside - y0;

        var steps = new List<AssemblyStep>();
        void Add(
            string phase, string title, string caption, string? check = null, string? caution = null,
            Func<Part, bool>? worksOn = null, (string Code, int Count)? screws = null, bool glue = false,
            Vec3? view = null, int people = 1, bool anchor = false, List<Part>? layout = null)
        {
            var number = steps.Count + 1;
            steps.Add(new AssemblyStep
            {
                Number = number,
                TitleKey = $"power-wall-{number}",
                Title = title,
                Phase = phase,
                Caption = caption,
                Check = check,
                Caution = caution,
                View = view,
                People = people,
                Anchor = anchor,
                Layout = layout,
                PartNumbers = [.. parts.Where(p => p.Step == number).Select(p => p.PartNumber).Distinct()],
                WorksOn = worksOn is null ? [] : [.. parts.Where(worksOn).Select(p => p.Id)],
                HardwareCodes = [.. glue ? [Glue] : Array.Empty<string>(), .. screws is { } x ? [x.Code] : Array.Empty<string>()],
                HardwareCounts = screws is { } c
                    ? new Dictionary<string, int> { [c.Code] = c.Count }
                    : new Dictionary<string, int>(),
            });
        }

        bool SheetPart(Part p) => p.Role == PartRole.Cut && p.Stock == PowerWallV1.PlywoodStock;

        Add("Prepare", "Check your tools",
            $"Each tool hangs through a {F(G.SlotWidth)} slot: the handle drops in and the head or battery foot rests on the bottom. Check every handle is no wider than {F(G.SlotWidth - 0.25m)} and every foot at least {F(2.5m)} wide.",
            check: $"Is one battery pack taller than {F(g.Pack.Height)} or longer than {F(g.Pack.Length)}? Pick the closest kit on the plan before you cut.",
            worksOn: p => p.Group == "tool-0");

        Add("Prepare", "Find the studs",
            $"Find each stud where the rack will hang and mark its centre. The plan expects them {spacing}\" apart, the first {F(g.Studs[0])} in from the rack's left end. Leave about 13\" of clear wall below the rack for the hanging tools.",
            check: $"Do your marks match the plan's {studs} studs? If not, change the first stud distance on the plan before you cut.");

        Add("Cut", "Cut the sheet into strips", rip,
            check: "Each strip measures the same at both ends.",
            caution: "Use a straight edge clamped to the sheet as a saw guide. Many stores will make these cuts for you if you bring the list.",
            worksOn: SheetPart, view: Laid, layout: PowerWallLayouts.Strips(g, sheets));

        Add("Cut", "Cut the strips into parts", cutToLength,
            check: narrower
                ? "Every part matches its length and width on the cut list."
                : "Parts cut from the same strip are exactly the same width.",
            worksOn: SheetPart, view: Laid, layout: PowerWallLayouts.Pieces(g, sheets));

        Add("Cut", "Rip the cleats, cut the lip",
            $"On the {F(G.CleatStrip)} cleat strip (G), mark {F(G.CleatWidth)} in from one edge. Tilt the saw blade to 45 degrees and rip along the mark: the two halves are both cleats, each with one sloped edge. Cut the lip (J) from a 1x2, {F(iw)} long.",
            check: "Lay the two cleats sloped edge to sloped edge: they should fit back together into the flat strip.",
            caution: "Bevel rip: use the fence and a push stick, or a circular saw with a rip guide. Keep hands clear of the blade line.",
            worksOn: p => p.Id is "unit-cleat" or "wall-cleat" or "lip", view: Bevel,
            layout: PowerWallLayouts.Cleats(parts));

        Add("Shape", "Drill the slot holes",
            $"Draw each slot's centre line square in from the front edge of the bottom (A): the first {F(g.Pitch / 2)} from the left end, then every {F(g.Pitch)}. Mark each line {F(G.SlotDepth - G.SlotWidth / 2)} in from the front edge. With scrap clamped underneath so the back face doesn't splinter, drill a {F(G.SlotWidth)} hole on each mark.",
            check: $"Each hole's far edge is {F(G.SlotDepth)} in from the front edge.",
            worksOn: p => p.Id == "bottom", view: Slots);

        Add("Shape", "Cut the slots open",
            $"At each hole, draw two lines square in from the front edge, {F(G.SlotWidth / 2)} either side of the centre line, so they just touch the sides of the hole. Cut along both lines with a jigsaw, from the front edge into the hole. The waste drops out and the far half of the hole is the slot's round end.",
            check: $"Each slot is {F(G.SlotWidth)} wide and {F(G.SlotDepth)} deep from the front edge, with a round end.",
            worksOn: p => p.Id == "bottom", view: Slots);

        Add("Shape", "Mark the sides",
            $"Lay the sides (D, E) inside up, back edges together. From the bottom, mark {F(backMark)} at the back edge and {F(frontMark)} at the front edge, and join them for the charger shelf's underside. Draw the top shelf line {F(topMark)} up and drill a 1 1/2\" cord hole in D, centred {F(g.CordHoleCentre - y0)} up, {F(2.25m)} from the back.",
            check: "Hold the sides face to face: the lines should match exactly.",
            worksOn: p => p.Id is "side-left" or "side-right", view: Sides);

        Add("Box", "Fix the bottom",
            $"Stand the sides on their back edges. Glue the slotted bottom (A) between them, flush at the bottom and front, {F(t)} in from the back for the backer, and screw through each side with {depthJoint} screws ({bottomScrews} in all).",
            glue: true, screws: (LongScrew, bottomScrews));

        Add("Box", "Set the charger shelf",
            $"Glue the charger shelf (F) between the sides with its underside on the lines, back edge {F(t)} in from the back. Screw through each side with {shelfJoint} screws ({shelfScrews} in all).",
            check: "The shelf drops toward you, 1\" for every 4\" of depth, and its front edge sits level side to side.",
            glue: true, screws: (LongScrew, shelfScrews));

        Add("Box", "Add the lip",
            $"Glue the lip (J) on edge along the front of the charger shelf, its face flush with the shelf's front edge, and screw up through the shelf with {across} screws. It stops chargers and packs sliding off.",
            glue: true, screws: (LongScrew, across));

        Add("Box", "Set the top shelf",
            $"Glue and screw the top shelf (B) between the sides, {F(topMark)} up from the bottom and {F(t)} in from the back, {depthJoint} screws through each side ({topScrews} in all).",
            glue: true, screws: (LongScrew, topScrews));

        Add("Box", "Glue in the backer",
            $"Glue the backer (C) between the sides, behind the bottom and both shelves. Screw through each side into its edge, then through the backer into the bottom and both shelves ({backerScrews} screws in all); it squares the rack.",
            check: "Measure both diagonals of the front. They should match within 1/16\".",
            glue: true, screws: (LongScrew, backerScrews));

        Add("Cleats", "Fix the rack cleat",
            $"Glue a cleat (G) across the back, its top 1/2\" below the top of the sides, bevel at the bottom with the long point down and toward the wall. Drive {across} of the 1 1/4\" screws through it into the backer; longer screws would poke through inside the rack.",
            glue: true, screws: (ShortScrew, across), view: Back);

        Add("Cleats", "Add the bottom spacer",
            $"Glue the spacer (H) across the bottom of the back, flush with the bottom of the sides, and drive {across} of the 1 1/4\" screws into the backer. It holds the rack plumb on the wall.",
            glue: true, screws: (ShortScrew, across), view: Back);

        Add("Cleats", "Anchor the wall cleat",
            $"Screw the second cleat (G) level across the studs, bevel up and sloping down toward the wall, its bottom {F(g.WallCleatBottom)} up from the floor. Drive two 1/4 x 3 1/2\" flat-head structural screws into each of the {studs} studs, one 1\" from the top edge and one 1\" from the bottom, heads flush.",
            check: "Every screw bites into a stud, not just drywall, and the cleat reads level end to end.",
            caution: "Find the studs first. Drywall anchors alone will not hold a loaded rack.",
            screws: (WallScrew, 2 * studs), view: Back, anchor: true);

        Add("Hang", "Hang the rack",
            "Lift the rack and drop its cleat (G) over the wall cleat (G) so the bevels hook together.",
            check: "The spacer (H) sits flat on the wall and the sides read plumb.",
            caution: "Lift with a helper. Hang it only after every wall cleat screw is in a stud.",
            people: 2);

        Add("Hang", "Load the rack",
            "Slide each tool in from the front: drills and impact drivers sit upright on their heads, chuck toward the wall; multi-tools and grinders hang by the battery foot. Set the chargers and spare packs on the charger shelf against the lip, cords out through the side hole, and cases on top.",
            caution: "Take the battery off a tool before you hang it. Check the rack sits tight on its cleat before you load it.");

        int Total(string code) => steps.Sum(step => step.HardwareCounts.GetValueOrDefault(code));

        return (steps,
        [
            new(Glue, "Wood glue, 8 fl oz bottle", 1, HardwareUnit.Each),
            new(LongScrew, "#8 x 1 5/8\" wood screws", Total(LongScrew), HardwareUnit.Each),
            new(ShortScrew, "#8 x 1 1/4\" wood screws", Total(ShortScrew), HardwareUnit.Each),
            new(WallScrew, "1/4 x 3 1/2\" flat-head structural screws", Total(WallScrew), HardwareUnit.Each),
        ]);
    }
}
