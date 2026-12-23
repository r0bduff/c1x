using System.Globalization;
using Plans.Core.Results;
using Plans.Core.Units;
using G = Plans.Core.Plans.ColdFrame.ColdFrameGeometry;

namespace Plans.Core.Plans.ColdFrame;

/// <summary>
/// The cold frame's build (FR-D22, EP-Cold-Frame/ST-02): each step's words, hardware, worked-on parts and view, and the
/// hardware list totalled from the steps' counts (FR-D24).
/// </summary>
internal static class ColdFrameSteps
{
    private const string Screw = "exterior-screw", LongScrew = "exterior-screw-3in", RoofScrew = "roofing-screw",
        Hinge = "strap-hinge", Closure = "closure-strip", Foam = "foam-weatherstrip", Glue = "wood-glue";

    /// <summary>In the order the hardware list shows them.</summary>
    private static readonly (string Code, string Name, HardwareUnit Unit)[] Items =
    [
        (Screw, "#8 x 1 5/8\" exterior screws", HardwareUnit.Each),
        (LongScrew, "#10 x 3\" exterior screws", HardwareUnit.Each),
        (RoofScrew, "#10 x 1 1/2\" washered roofing screws", HardwareUnit.Each),
        (Hinge, "4\" galvanized T-hinges, with screws", HardwareUnit.Each),
        (Closure, "Foam closure strips to match the panels, 36\"", HardwareUnit.Each),
        (Foam, "Closed-cell foam weatherstrip, 3/8\" wide", HardwareUnit.Feet),
        (Glue, "Waterproof wood glue, 8 fl oz", HardwareUnit.Each),
    ];

    /// <summary>
    /// One step before numbering. <see cref="At"/> is its number with two or more lids, which the parts it installs
    /// carry; <see cref="Rafters"/> steps are left out of a one-lid build and the rest renumber.
    /// </summary>
    private sealed record Def(int At, string Key, string Phase, string Title, string Caption)
    {
        public bool Rafters { get; init; }
        public Func<Part, bool>? WorksOn { get; init; }
        public (string Code, int Count)[] Hardware { get; init; } = [];
        public string? Check { get; init; }
        public string? Caution { get; init; }
        public int People { get; init; } = 1;
        public Vec3? View { get; init; }
    }

    public static (List<AssemblyStep> Steps, List<Part> Parts, List<HardwareItem> Hardware) Build(G g, IReadOnlyList<Part> parts)
    {
        var (n, k) = (g.Lids, g.Rise);
        var joints = n - 1;

        // ---- words ----
        static string In(decimal inches) => InchFormatter.Format(inches);
        static string Count(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";
        string Length(string number) => In(parts.First(p => p.PartNumber == number).Length);
        var slope = Math.Round(g.SlopeDegrees, 1, MidpointRounding.AwayFromZero).ToString("0.#", CultureInfo.InvariantCulture);
        var top = k == 1 ? "H" : k == 2 ? "J" : "K";
        var feet = (int)Math.Ceiling(parts.Where(p => p.PartNumber == "H-02").Sum(p => p.Length) / 12);
        var centres = Enumerable.Range(1, joints).Select(g.JointCentre).ToList();

        var posts = $"Cut 2 back corner posts (A) at {Length("P-01")} and 2 front corner posts (B) at {Length("P-02")} from 2x2."
            + (joints > 0
                ? $" From 2x4, cut {Count(joints, "back joint post", "back joint posts")} (C) at {Length("P-03")} and {Count(joints, "front joint post", "front joint posts")} (D) at {Length("P-04")} to the long point, each with its top beveled {slope} degrees (saw blade tilted, board flat)."
                : "");

        // Over one board length each course is two boards, joined on the joint post nearest that length (FR-D16).
        var walls = g.Spliced
            ? $"Each course is two boards, joined on the joint post at {In(centres.MinBy(x => Math.Abs(x - g.Board.LengthsAvailable.Max())))}. Cut {G.FrontCourses} front boards (E) at {Length("F-01")}, square the ends of {g.BackCourses} back boards (F) at {Length("B-01")}, and cut {G.FrontCourses + g.BackCourses} short boards (L) at {Length("W-01")}. The boards stay full width, with no ripping."
            : $"Cut {G.FrontCourses} front boards (E) at {Length("F-01")} and square the ends of {g.BackCourses} back boards (F) at {Length("B-01")}. Every course is a whole board, with no ripping.";

        var shaped = k == 1
            ? "Cut the tapered pair (H) from the cut list"
            : $"Cut the shaped boards in pairs from the cut list ({(k == 2 ? "H" : "H, J")}), then cut the top pair ({top}) from their offcuts";
        var sides = $"Cut 8 side boards (G) at {Length("S-01")}. {shaped}: mark along the top edge and across the end, join the marks with a straightedge and cut on the line.";

        var backPosts = joints > 0
            ? $" and joint posts (C), centred at {string.Join(" and ", centres.Select(In))} from the left,"
            : "";
        var frontPosts = joints > 0
            ? " and joint posts (D), with the joints at the same centres as on the back wall and the beveled tops sloping down toward the boards,"
            : "";
        var l = g.Spliced ? ", L" : "";

        // ---- hardware counts (FR-D24) ----
        // Every post a wall board crosses; a spliced board's two ends count one each.
        var crossings = n + 1 + (g.Spliced ? 1 : 0);
        // A side board crosses the back post, and the front one too up to the front wall's height.
        var sideCrossings = 2 * (2 * G.FrontCourses + k);

        // ---- the steps in order ----
        static Func<Part, bool> Numbered(params string[] numbers) => p => numbers.Contains(p.PartNumber);

        Def[] defs =
        [
            new(1, "pick-spot", "Prepare", "Pick and level the spot",
                $"Pick a spot in full sun with the long side facing south. Clear the grass from an area {In(g.Width)} by {In(g.Depth)} and rake it level.")
            {
                Check = "Lay a straight board and a level across the spot both ways. The bubble should sit within its lines.",
            },
            new(2, "cut-posts", "Cut", "Cut the posts", posts) { WorksOn = Numbered("P-01", "P-02", "P-03", "P-04") },
            new(3, "cut-walls", "Cut", "Cut the front and back boards", walls) { WorksOn = Numbered("F-01", "B-01", "W-01") },
            new(4, "cut-sides", "Cut", "Cut the side boards", sides)
            {
                WorksOn = Numbered("S-01", "S-02", "S-03", "S-04"),
                Check = "Lay each pair face to face. The two boards should match exactly.",
            },
            new(5, "cut-rafters", "Cut", "Cut the rafters",
                joints == 0 ? "" : $"From 2x4, cut {Count(joints, "rafter", "rafters")} (M) at {Length("R-01")} long point to long point, both ends beveled {slope} degrees and parallel, so the ends stand plumb when the rafter lies flat on the slope.")
            {
                Rafters = true, WorksOn = Numbered("R-01"),
            },
            new(6, "cut-lid-frames", "Cut", "Cut the lid frames",
                $"For {Count(n, "lid", "lids")}, cut {2 * n} end rails (N) at {Length("L-01")}, {3 * n} stiles (P) at {Length("L-02")} and {2 * n} middle rails (Q) at {Length("L-03")}, all from 2x2.")
            {
                WorksOn = Numbered("L-01", "L-02", "L-03"),
            },
            new(7, "cut-panels", "Cut", "Cut the roof panels",
                string.Create(CultureInfo.InvariantCulture, $"Cut {Count(n, "roof panel", "roof panels")}, {g.PanelLength / 12:0.#} ft long, in half, square across the ribs, to make {2 * n} pieces (R) {Length("G-01")} long. Clamp a straight board across, score with a utility knife or cut with a fine-tooth blade, and never cut along the ribs."))
            {
                WorksOn = Numbered("G-01"),
                Caution = "Wear eye protection. Note which face is marked UV; it faces the sky.",
            },
            new(8, "cut-pulls-props", "Cut", "Cut the pulls and prop sticks",
                $"Cut {Count(n, "pull", "pulls")} (S) at {Length("K-01")} and {Count(n, "prop stick", "prop sticks")} (T) at {Length("K-02")} from 1x2. Cut three notches in each prop stick, 1\" wide and 3/4\" deep, at 5\", 9\" and 13\" from one end.")
            {
                WorksOn = Numbered("K-01", "K-02"),
            },
            new(9, "build-back", "Box", "Build the back wall",
                $"Lay the back corner posts (A){backPosts} flat, bottoms on a line, corner posts 3/4\" in from the ends. Screw on {g.BackCourses} back boards (F{l}) from the bottom up, edges tight, two 1 5/8\" screws into every post they cross.")
            {
                Hardware = [(Screw, 2 * g.BackCourses * crossings)],
                Check = "Measure both diagonals of the wall. They should match within 1/8\".",
                View = new(0.35m, 0.45m, 1m),
            },
            new(10, "build-front", "Box", "Build the front wall",
                $"Lay the front corner posts (B){frontPosts} flat, bottoms on a line. Screw on {G.FrontCourses} front boards (E{l}) with the outer ends flush with the corner posts.")
            {
                Hardware = [(Screw, 2 * G.FrontCourses * crossings)],
            },
            new(11, "join-sides", "Box", "Join the sides",
                $"Stand the back and front walls up on the spot. Fit the side boards course by course from the ground, G first and {top} last, back ends tight to the back wall, and screw each into the posts it crosses.")
            {
                Hardware = [(Screw, 2 * sideCrossings)], People = 2,
                Check = "Measure the box's diagonals across the top of the bed. Push it square until they match within 1/8\".",
            },
            new(12, "fit-rafters", "Box", "Fit the rafters",
                "Set each rafter (M) flat on its pair of joint posts (C, D), beveled ends plumb against the walls, and drive two 3\" screws down through it into each post, heads flush.")
            {
                Rafters = true, WorksOn = Numbered("P-03", "P-04"), Hardware = [(LongScrew, 4 * joints)],
                Check = "A straightedge laid across from side to side touches each rafter along its length.",
            },
            new(13, "check-slope", "Box", "Check the slope",
                "Lay a straightedge from side to side at several points down the slope. Plane any edge that stands proud until the straightedge touches every top edge.")
            {
                WorksOn = Numbered("S-02", "S-03", "S-04", "R-01"),
                Check = $"An angle finder or phone level on a side reads {slope} degrees.",
                View = new(1m, 0.15m, 0.1m),
            },
            new(14, "level-box", "Box", "Level the box",
                "Check the box with a level along the front and both sides. Dig out under the high corners until the posts sit flat on the ground and the bubble sits within its lines.")
            {
                WorksOn = Numbered("P-01", "P-02", "P-03", "P-04"), People = 2,
                Check = "Measure the diagonals again. They should still match within 1/8\".",
            },
            new(15, "seal-edges", "Box", "Seal the top edges",
                $"Stick foam weatherstrip along the top edges of the front wall and both sides{(joints > 0 ? " and on each rafter, two strips" : "")}, about {feet} ft in all, so the lids seal when closed.")
            {
                Hardware = [(Foam, feet)],
            },
            new(16, "build-lid-frames", "Lids", "Build the lid frames",
                "For each lid, glue the end rails (N) to the ends of 3 stiles (P), outer stiles flush with the rail ends and the middle one centred, and drive one 3\" screw through the rail into each stile. Fit the 2 middle rails (Q) halfway along, between the stiles, with a 3\" screw through the stile into each end.")
            {
                Hardware = [(LongScrew, 10 * n), (Glue, 1)],
                Check = "Measure the diagonals. They should match within 1/8\".",
                Caution = "Cedar splits. Drill a pilot hole for every screw.",
            },
            new(17, "fit-closures", "Lids", "Fit the closure strips",
                "Stick foam closure strips along the top of both end rails (N), centred on the rail, so they fill the ribs under the panels.")
            {
                WorksOn = Numbered("L-01"),
                Hardware = [(Closure, n * (int)Math.Ceiling(2 * g.PanelCover / 36))],   // sold in 36" lengths
            },
            // The free sample step: no measurement from the build (FR-D23).
            new(18, "fasten-panels", "Lids", "Fasten the roof panels",
                "Lay two panels (R) on each frame, UV side up, ribs running from back to front, overlapping by two ribs and centred side to side. Drill 1/4\" holes through the top of every other rib over each rail and drive a washered roofing screw in each, snug only.")
            {
                Hardware = [(RoofScrew, 30 * n)],
                Caution = "Snug the screws, never tight. A crushed washer leaks and a dimpled panel cracks in the cold.",
            },
            new(19, "hang-lids", "Lids", "Hang the lids",
                $"Set each lid on the box, back edge flush with the back wall{(joints > 0 ? " and 1/2\" from the next lid over the rafter" : "")}. Fix two 4\" T-hinges per lid, 4\" in from each side: the T leaf on the lid's back rail, the strap down the back wall. Screw a pull (S) to the middle of the front rail.")
            {
                WorksOn = p => p.PartNumber == "L-01" && p.Id.EndsWith("-back", StringComparison.Ordinal),
                Hardware = [(Hinge, 2 * n), (Screw, 2 * n)], People = 2,
                Check = joints == 0
                    ? "The lid closes flat on the foam all round and opens freely."
                    : "Each lid closes flat on the foam all round and opens without rubbing its neighbour.",
                View = new(-0.3m, 0.7m, -1m),
            },
            new(20, "fill-prop", "Finish", "Fill the bed and prop the lids",
                string.Create(CultureInfo.InvariantCulture, $"Fill the bed with garden soil to about 1\" below the top of the second course ({In(g.BedTop - 1)} deep, about {g.SoilCubicFeet:0.#} cubic feet). To vent, open a lid, stand a prop stick (T) on the front wall and rest the front rail in a notch. Store the sticks on edge on the soil inside the front wall."))
            {
                WorksOn = p => p.MovesWith is not null || p.Role == PartRole.Context,   // every lid, and the soil
                Check = "The lid stays put in every notch.",
                Caution = "Prop the lids open on sunny days above about 50 F, or the plants can cook.",
                View = new(0.3m, 0.25m, 1m),
            },
        ];

        // ---- number them ----
        var kept = defs.Where(d => joints > 0 || !d.Rafters).ToList();
        var numberOf = kept.Select((d, i) => (d.At, Number: i + 1)).ToDictionary(x => x.At, x => x.Number);
        var numbered = parts.Select(p => p.Step is { } at ? p with { Step = numberOf[at] } : p)
            .OrderBy(p => p.Step ?? int.MaxValue).ThenBy(p => p.Id, StringComparer.Ordinal)
            .ToList();

        List<AssemblyStep> steps =
        [
            .. kept.Select((d, i) =>
            {
                var hardware = d.Hardware.Where(h => h.Count > 0).ToDictionary(h => h.Code, h => h.Count);
                return new AssemblyStep
                {
                    Number = i + 1,
                    TitleKey = d.Key,
                    Title = d.Title,
                    Phase = d.Phase,
                    Caption = d.Caption,
                    Check = d.Check,
                    Caution = d.Caution,
                    People = d.People,
                    View = d.View ?? ColdFrameV1.View,
                    PartNumbers = [.. numbered.Where(p => p.Step == i + 1).Select(p => p.PartNumber).Distinct()],
                    WorksOn = d.WorksOn is null ? [] : [.. numbered.Where(d.WorksOn).Select(p => p.Id)],
                    HardwareCodes = [.. hardware.Keys],
                    HardwareCounts = hardware,
                };
            }),
        ];

        var totals = steps.SelectMany(s => s.HardwareCounts).GroupBy(h => h.Key)
            .ToDictionary(h => h.Key, h => h.Sum(x => x.Value));

        return (steps, numbered,
            [.. Items.Where(i => totals.ContainsKey(i.Code)).Select(i => new HardwareItem(i.Code, i.Name, totals[i.Code], i.Unit))]);
    }
}
