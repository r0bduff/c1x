using Plans.Core.Results;
using Plans.Core.Units;
using G = Plans.Core.Plans.FileCabinetWorkbench.FileCabinetWorkbenchGeometry;

namespace Plans.Core.Plans.FileCabinetWorkbench;

/// <summary>
/// The workbench's build, one action a step, in eight phases (EP-File-Cabinet-Workbench/ST-02). Gives each part the
/// number of the step that adds it, and totals the hardware from the steps' counts.
/// </summary>
internal static class FileCabinetWorkbenchSteps
{
    private const string WallScrew = "wall-screw", PocketScrew = "pocket-screw-1-1-4in", ShortScrew = "wood-screw-1-1-4in",
        MidScrew = "wood-screw-1-5-8in", LongScrew = "wood-screw-2in", Brad = "brad-1-1-4in", Cement = "contact-cement",
        Glue = "wood-glue", SawBolt = "saw-bolt";

    private static readonly Dictionary<string, string> HardwareNames = new()
    {
        [WallScrew] = "1/4 x 3 1/2 in flat-head structural screws",
        [PocketScrew] = "#8 x 1 1/4 in coarse-thread pocket screws",
        [ShortScrew] = "#8 x 1 1/4 in flat-head wood screws",
        [MidScrew] = "#8 x 1 5/8 in flat-head wood screws",
        [LongScrew] = "#8 x 2 in flat-head wood screws",
        [Brad] = "1 1/4 in brad nails (18 gauge)",
        [Cement] = "Contact cement",
        [Glue] = "Wood glue",
        [SawBolt] = "5/16 x 3 in hex bolt with two flat washers and a nylon lock nut",
    };

    /// <summary>One step before numbering; <see cref="When"/> false leaves it out.</summary>
    private sealed record Def(string Phase, string Title, string Caption)
    {
        public bool When { get; init; } = true;
        public Func<Part, bool>? Adds { get; init; }
        public Func<Part, bool>? WorksOn { get; init; }
        public (string Code, int Count)[] Hardware { get; init; } = [];
        public string? Check { get; init; }
        public string? Caution { get; init; }
        public int People { get; init; } = 1;
    }

    public static (List<AssemblyStep> Steps, List<Part> Parts, List<HardwareItem> Hardware) Build(G g, IReadOnlyList<Part> parts)
    {
        var letters = FileCabinetWorkbenchV1.Letters;
        var n = g.Cabinets;
        var (d, w) = (g.BoxDepth, g.BoxWidth);

        // ---- which parts ----
        static bool Unit1(Part p) => p.Id.StartsWith("u1-", StringComparison.Ordinal);
        static bool Unit2(Part p) => p.Id.StartsWith("u2-", StringComparison.Ordinal);
        static bool Side(Part p) => p.Id.Contains("-side-", StringComparison.Ordinal);
        static bool Bottom(Part p) => p.Id.EndsWith("-bottom", StringComparison.Ordinal);
        static bool Top(Part p) => p.Id.EndsWith("-top", StringComparison.Ordinal);
        static bool Strip(Part p) => p.Id.Contains("-strip-", StringComparison.Ordinal);
        static bool Mdf(Part p) => p.Id.EndsWith("-mdf", StringComparison.Ordinal);
        static bool Laminate(Part p) => p.Id.StartsWith('u') && p.Id.Contains("-laminate", StringComparison.Ordinal);
        static bool ShelfLaminate(Part p) => p.Id == "station-laminate";
        static bool Rail(Part p) => p.Id.Contains("-rail-", StringComparison.Ordinal);
        static bool Cross(Part p) => p.Id.Contains("-cross-", StringComparison.Ordinal);
        static bool Cleat(Part p) => p.Id.StartsWith("station-cleat-", StringComparison.Ordinal);
        static bool Foot(Part p) => p.Id.Contains("-foot-", StringComparison.Ordinal);
        static bool FrontTrim(Part p) => p.Id.Contains("-trim-front", StringComparison.Ordinal);
        static bool EndTrim(Part p) => p.Id.EndsWith("-trim-left", StringComparison.Ordinal) || p.Id.EndsWith("-trim-right", StringComparison.Ordinal);
        static bool Band(Part p) => p.Id == "station-band";
        static bool Shelf(Part p) => p.Id == "station-shelf";
        static bool Saw(Part p) => p.Id.StartsWith("saw-", StringComparison.Ordinal);
        static bool Vac(Part p) => p.Id.StartsWith("vac-", StringComparison.Ordinal);
        static bool Box(Part p) => Side(p) || Bottom(p) || Top(p) || Strip(p);

        // ---- words ----
        string Cut(decimal inches) => InchFormatter.Format(inches);
        string Letter(Func<Part, bool> which) => parts.FirstOrDefault(which) is { } p ? letters[p.PartNumber] : "";
        static string List(IEnumerable<string> items)
        {
            var all = items.ToList();
            return all.Count < 2 ? string.Concat(all) : $"{string.Join(", ", all.SkipLast(1))} and {all[^1]}";
        }

        // "4 sides (A) at 28 1/2"" or, for a single one, "the bottom (B) at ..."; one entry a letter.
        IEnumerable<string> Kinds(Func<Part, bool> which, string one, string many, Func<Part, string> size) =>
            parts.Where(which).GroupBy(p => letters[p.PartNumber]).Select(k =>
                $"{(k.Count() == 1 ? $"the {one}" : $"{k.Count()} {many}")} ({k.Key}){size(k.First())}");
        string Kind(Func<Part, bool> which, string one, string many, Func<Part, string> size) => List(Kinds(which, one, many, size));

        // Both letters of a split piece, "F" or "F and U".
        string HalfLetters(Func<Part, bool> which) => List(parts.Where(which).Select(p => letters[p.PartNumber]).Distinct());

        static int Spaced(decimal length, decimal pitch) => Math.Max(2, (int)Math.Ceiling((length - 4) / pitch) + 1);

        // ---- counts, for one unit (FC-D29, FC-D30) ----
        var strips = parts.Count(p => Unit1(p) && Strip(p));
        var feet = parts.Count(p => Unit1(p) && Foot(p));
        var joint = Spaced(d, 6);
        var mdfScrews = 2 * Spaced(w, 8) + 2 * (Spaced(d, 8) - 2);
        var brads = (g.Split ? 2 * Spaced(g.LeftHalf, 8) : Spaced(g.TopLength, 8)) + 2 * Spaced(d + g.TrimThickness, 8);

        (string, int)[] frameHardware = [(WallScrew, 4 * (n + 1))];
        (string, int)[] footHardware = [(WallScrew, 4 * feet)];
        (string, int)[] sideHardware = [(PocketScrew, 2 * joint), (Glue, 1)];
        (string, int)[] stripHardware = [(PocketScrew, 2 * strips)];
        (string, int)[] topHardware = [(PocketScrew, 2 * joint + 2 * strips)];
        (string, int)[] baseHardware = [(LongScrew, 4 * n)];
        (string, int)[] mdfHardware = [(ShortScrew, mdfScrews)];
        (string, int)[] trimHardware = [(Brad, brads)];

        // The second unit takes the first's, without the one bottle of glue (FC-D37).
        (string, int)[] secondHardware = [.. new[] { frameHardware, footHardware, sideHardware, stripHardware, topHardware, baseHardware, mdfHardware, trimHardware }
            .SelectMany(h => h).Where(h => h.Item1 != Glue && h.Item2 > 0)
            .GroupBy(h => h.Item1).Select(h => (h.Key, h.Sum(x => x.Item2)))];

        // ---- captions that change with the build (requirement 3) ----
        var half = d == G.MinBoxDepth ? "in half, " : "";      // only the shallowest box is half a sheet deep
        var mdfTops = Kind(Mdf, "MDF top", "MDF tops", p => $" {Cut(p.Size.X)} by {Cut(p.Size.Z)}");
        var fromRest = g.Saw ? $", and the saw shelf ({Letter(Shelf)}) at {Cut(g.StationWidth)} from what's left" : "";

        var oversize = g.Split ? 0.25m : 0.5m;                 // a half is over only at its outside end
        string LaminateSize(Part p, decimal extra) => $" {Cut(p.Size.X + extra)} by {Cut(p.Size.Z + 0.5m)}";
        var laminateCut = "Cut " + Kind(Laminate, g.Split ? "laminate half" : "laminate top", g.Split ? "laminate halves" : "laminate tops",
            p => LaminateSize(p, oversize));
        if (g.Split)
            laminateCut += ", square and clean on the end where they meet";
        if (g.Saw)
            laminateCut += $", and the shelf laminate ({Letter(ShelfLaminate)}){LaminateSize(parts.First(ShelfLaminate), 0.5m)}";
        var each = g.Saw || parts.Count(Laminate) > 1 ? "Each" : "It";
        laminateCut += $". {each} is 1/2\" bigger than its top both ways{(g.Split ? " at its outside edges" : "")}, so you can trim it flush later.";

        var frontTrims = Kinds(FrontTrim, g.Split ? "front trim half" : "front trim", g.Split ? "front trim halves" : "front trims",
            p => $" at {Cut(p.Size.X)}");
        var endTrims = Kind(EndTrim, "end trim", "end trims", p => $" at {Cut(p.Size.Z)}");
        var trimCut = "From 1x2, cut "
            + (g.Split ? $"{List(frontTrims)}, square where they meet in the middle, and {endTrims}" : List(frontTrims.Append(endTrims)))
            + ", mitered 45 degrees where they meet at the front corners, lengths to the long point."
            + (g.Saw ? $" Cut the shelf band ({Letter(Band)}) square at {Cut(g.StationWidth)}." : "");

        var marks = Enumerable.Range(1, n - 1).Select(k => Cut(g.CrossOffset(k) + g.RailThickness / 2)).ToList();
        var middle = marks.Count == 0 ? "" : $" and one centered at {List(marks)} from the left end";

        var inCorners = w > 72
            ? $"Stand a foot ({Letter(Foot)}) in each inside corner and two more against the right side of the "
              + $"{new[] { "first", "second", "third", "fourth" }[n / 2]} cross piece ({Letter(Cross)}) from the left, one at each rail, all flat on the floor."
            : $"Stand a foot ({Letter(Foot)}) in each inside corner, flat on the floor.";

        var stripHoles = n > 1 ? $" and two at each end of every strip ({Letter(Strip)}) on one face" : "";
        var sideHoles = $"{joint} along the top edge of each side ({Letter(Side)}) on its inside face";
        var holes = $"Set the pocket hole jig for 3/4\" stock and drill {joint} along each end of the bottom ({Letter(Bottom)}) on its underside"
            + (n > 1 ? $", {sideHoles}{stripHoles}." : $" and {sideHoles}.");

        var bottomMarks = Enumerable.Range(1, n - 1).Select(k => k * g.SlotWidth + (k - 1) * g.P).ToList();

        var sides = n > 1 ? "sides and strips" : "sides";
        var trim = g.Split
            ? $"Glue and nail the front trim halves ({HalfLetters(FrontTrim)}) across the front, butted tight at the middle, and an end trim ({Letter(EndTrim)}) on each end"
            : $"Glue and nail the front trim ({Letter(FrontTrim)}) across the front and an end trim ({Letter(EndTrim)}) on each end";
        var stickDown = g.Split
            ? $"Brush contact cement on the MDF and trim and on the back of both laminate halves ({HalfLetters(Laminate)}), and let it dry. Over dowels, lay the first half with its clean end on the middle, then the second butted tight to it, pulling the dowels out as you go. Roll both down hard with a J-roller, middle out."
            : $"Brush contact cement on the MDF and trim and on the back of the laminate ({Letter(Laminate)}), and let both dry until they don't stick to a knuckle. Lay dowels across the top, set the laminate on them overhanging all round, and pull them out from the middle. Roll it down hard with a J-roller, middle out.";
        var free = g.CabinetDepth < d ? $" Each leaves {Cut(d - g.CabinetDepth)} free at the back." : "";

        // ---- the steps in order (requirement 1) ----
        List<Def> defs =
        [
            new("Prepare", "Measure your cabinets",
                $"Measure every cabinet and use the largest: {Cut(g.CabinetWidth)} wide, {Cut(g.CabinetDepth)} deep and {Cut(g.CabinetHeight)} tall. Same numbers? Carry on.")
            {
                WorksOn = p => p.Id.StartsWith("u1-cabinet-1-", StringComparison.Ordinal),
                Check = "Different numbers: change the cabinet sizes on the plan before you cut.",
            },
            new("Prepare", "Measure your saw",
                $"Measure your miter saw from the bottom of its base to the top of its table: {Cut(g.SawDrop)}. Same number? Carry on.")
            {
                When = g.Saw, WorksOn = Saw, Check = "Different number: change the saw drop on the plan before you cut.",
            },
            new("Cut", "Rip the plywood",
                $"Rip the plywood into strips {Cut(d)}{(n > 1 ? $" and {Cut(G.StripDepth)}" : "")} wide, as the sheet layout shows.")
            {
                WorksOn = Box, Caution = "Long rips: support both sides of the cut and run the saw against a straight guide.",
            },
            new("Cut", "Crosscut the box parts", "Crosscut " + List(
            [
                .. Kinds(Side, "side", "sides", p => $" at {Cut(p.Size.Y)}"),
                .. Kinds(Bottom, "bottom", "bottoms", p => $" at {Cut(p.Size.X)}"),
                .. Kinds(Top, "top", "tops", p => $" at {Cut(p.Size.X)}"),
                .. Kinds(Strip, "strip", "strips", p => $" at {Cut(p.Size.Y)}"),
            ]) + ".")
            {
                WorksOn = Box,
            },
            new("Cut", "Cut the MDF tops", $"Rip the MDF {half}{Cut(d)} wide, and cut {mdfTops}{fromRest}.")
            {
                WorksOn = p => Mdf(p) || Shelf(p),
            },
            new("Cut", "Cut the laminate", laminateCut)
            {
                WorksOn = p => Laminate(p) || ShelfLaminate(p),
                Caution = "Laminate chips and splinters: cut it with a fine-tooth blade, face down under a circular saw, and wear eye protection.",
            },
            new("Cut", "Cut the 2x4 base parts",
                "From 2x4, cut "
                + $"{Kind(Rail, "base rail", "base rails", p => $" at {Cut(p.Size.X)}")} and {Kind(Cross, "cross piece", "cross pieces", p => $" at {Cut(p.Size.Z)}")}"
                + (g.Saw ? $", and {Kind(Cleat, "shelf cleat", "shelf cleats", p => $" at {Cut(p.Size.Z)}")}" : "") + ".")
            {
                WorksOn = p => Rail(p) || Cross(p) || Cleat(p),
            },
            new("Cut", "Cut the feet", $"From 4x4, cut {parts.Count(Foot)} feet ({Letter(Foot)}), each {Cut(g.BaseTop)} long.")
            {
                When = feet > 0, WorksOn = Foot,
                Caution = "Short blocks: clamp the 4x4 to the saw's fence and keep your hands clear of the blade.",
            },
            new("Cut", "Cut the trim", trimCut) { WorksOn = p => FrontTrim(p) || EndTrim(p) || Band(p) },
            new("Base", "Build the base frame",
                $"Set two base rails ({Letter(Rail)}) on edge and fit a cross piece ({Letter(Cross)}) between them at each end{middle}, so the frame is {Cut(g.BaseDepth)} deep. Drive two 3 1/2\" screws through the rail into each end of each cross piece.")
            {
                Adds = p => Unit1(p) && (Rail(p) || Cross(p)), Hardware = frameHardware,
                Check = "Measure both diagonals. They should match within 1/16\".",
            },
            new("Base", "Screw in the feet",
                $"Turn the frame upside down on a flat floor. {inCorners} Drive two 3 1/2\" screws through the rail and two through the cross piece into each foot.")
            {
                When = feet > 0, Adds = p => Unit1(p) && Foot(p), Hardware = footHardware,
                Check = "Turn it over where the bench will go. It should sit flat without rocking.",
            },
            new("Box", "Drill the pocket holes", holes)
            {
                WorksOn = p => Side(p) || Bottom(p) || Strip(p),
                Check = "Lay the parts out. Every hole should be on a face the base, the top or a cabinet will hide.",
            },
            new("Box", "Mark the strip lines",
                $"Square a line across the inside face of the bottom ({Letter(Bottom)}) at {List(bottomMarks.Select(Cut))} from its left end, and of the top ({Letter(Top)}) at {List(bottomMarks.Select(m => Cut(m + g.P)))}. Each line is a strip's left face.")
            {
                When = n > 1, WorksOn = p => Unit1(p) && (Bottom(p) || Top(p)),
            },
            new("Box", "Join the sides to the bottom",
                $"Work with the box lying on its back. Glue each end of the bottom ({Letter(Bottom)}) to the inside face of a side ({Letter(Side)}), flush at the bottom, front and back, and drive {joint} pocket screws 1 1/4\" long into each side.")
            {
                Adds = p => Unit1(p) && (Bottom(p) || Side(p)), Hardware = sideHardware,
                Check = "Hold a framing square in each corner. Each side should be square to the bottom.",
            },
            new("Box", "Set in the strips",
                $"Glue a strip ({Letter(Strip)}) on edge at each line, one flush with the front and one flush with the back, its pocket holes facing the same way. Drive two pocket screws 1 1/4\" long through each strip into the bottom.")
            {
                When = n > 1, Adds = p => Unit1(p) && Strip(p), Hardware = stripHardware,
                Check = "Hold a square against each strip. It should stand square to the bottom.",
            },
            new("Box", "Screw on the top",
                $"Glue the top edges of the {sides} and set the top ({Letter(Top)}) on them, flush all round. Drive pocket screws through every hole in the {sides} into the top.")
            {
                Adds = p => Unit1(p) && Top(p), Hardware = topHardware,
                Check = "Measure both diagonals of the front. They should match within 1/16\".",
            },
            new("Box", "Fix the box to the base",
                "With a helper, stand the box up and set it on the base, flush at the back and both ends. The base stops 3\" short of the box's front, leaving room for your toes. Drive two 2\" screws down through the bottom into each rail in every bay.")
            {
                WorksOn = p => Unit1(p) && Box(p), Hardware = baseHardware, People = 2,
            },
            new("Top", "Glue down the MDF top",
                $"Spread glue on the top ({Letter(Top)}) and set the MDF top ({Letter(Mdf)}) on it, flush all round. Screw it down with {mdfScrews} screws 1 1/4\" long, 1\" in from the edges and no more than 8\" apart, heads countersunk flush.")
            {
                Adds = p => Unit1(p) && Mdf(p), Hardware = mdfHardware,
                Check = "Run a hand over every screw head. None should stand proud, or it will show through the laminate.",
            },
            new("Top", "Nail on the trim",
                $"{trim}, miters closed and tops flush with the MDF ({Letter(Mdf)}), with {brads} brad nails 1 1/4\" long. Leave the back bare.")
            {
                Adds = p => Unit1(p) && (FrontTrim(p) || EndTrim(p)), Hardware = trimHardware,
                Check = "Slide a straightedge across each joint. The trim should sit flush with the MDF; sand down any high spot.",
            },
            new("Top", "Glue down the laminate", stickDown)
            {
                Adds = p => Unit1(p) && Laminate(p), Hardware = [(Cement, 1)],
                Check = "Tap the top all over. A hollow sound is a loose spot: roll it again, pressing harder.",
                Caution = "Contact cement fumes: open the door and keep flames away. The laminate grabs on first touch, so place it once.",
            },
            new("Top", "Trim the laminate flush",
                "Run a router with a flush-trim bit round the edge, its bearing on the trim and the back of the MDF, until the laminate is flush all round. Ease the sharp edge with a file.")
            {
                WorksOn = p => Unit1(p) && Laminate(p),
                Caution = "Wear eye protection, and feed the router counterclockwise round the top so it doesn't pull away from you.",
            },
            new("Cabinets", "Slide in the cabinets",
                $"With a helper, slide a cabinet into each bay, its front flush with the front of the box.{free}")
            {
                Adds = p => Unit1(p) && p.Group is not null, People = 2,
                Check = $"Each drawer should open without touching the {(n > 1 ? "strips" : "sides")} or the trim.",
            },
            new("Second unit", "Build the second unit", "")
            {
                When = g.Saw, Adds = Unit2, Hardware = secondHardware, People = 2,
            },
            new("Miter saw station", "Set the units apart",
                $"With a helper, stand the second unit's box {Cut(g.StationWidth)} from the first's, fronts in line. Lay the saw shelf ({Letter(Shelf)}) flat on the floor between them as a spacer, then lift it out.")
            {
                When = g.Saw, WorksOn = p => Unit2(p) || Shelf(p), People = 2,
                Check = "Lay a level across both counters. Shim under the base until it reads level.",
            },
            new("Miter saw station", "Screw on the shelf cleats",
                $"Mark a line {Cut(g.ShelfBottom - g.BaseTop)} up from the bottom edge of each side ({Letter(Side)}) facing the station. Glue and screw a cleat ({Letter(Cleat)}) on edge with its top on the line, flush front and back, with {joint} screws 2\" long.")
            {
                When = g.Saw, Adds = Cleat, Hardware = [(LongScrew, 2 * joint)],
                Caution = "Use 2\" screws here. Longer ones come through the side into the cabinet bay.",
            },
            new("Miter saw station", "Nail on the shelf band",
                $"Lift the saw shelf ({Letter(Shelf)}) onto sawhorses. Glue its front edge and nail the shelf band ({Letter(Band)}) across it with {Spaced(g.StationWidth, 8)} brad nails 1 1/4\" long, its top flush with the shelf.")
            {
                When = g.Saw, Adds = p => Shelf(p) || Band(p), Hardware = [(Brad, Spaced(g.StationWidth, 8))],
            },
            new("Miter saw station", "Laminate the saw shelf",
                $"Glue the shelf laminate ({Letter(ShelfLaminate)}) to the shelf and its band with contact cement and roll it down hard, as on the top. Trim it flush all round with the router.")
            {
                When = g.Saw, Adds = ShelfLaminate,
            },
            new("Miter saw station", "Fit the saw shelf",
                $"Set the saw shelf ({Letter(Shelf)}) on the cleats ({Letter(Cleat)}), flush front and back, and drive {joint} screws 1 5/8\" long down into each cleat.")
            {
                When = g.Saw, WorksOn = p => Shelf(p) || Band(p) || ShelfLaminate(p), Hardware = [(MidScrew, 2 * joint)],
                Check = "Lay a level on the shelf. It should read level both ways.",
            },
            new("Miter saw station", "Bolt down the saw",
                "Center the saw on the shelf and mark through the 4 holes in its base. Drill a 3/8\" hole at each mark and bolt the saw down with 5/16\" by 3\" bolts, a washer each side and a lock nut under the shelf.")
            {
                When = g.Saw, Adds = Saw, WorksOn = Saw, Hardware = [(SawBolt, 4)],
                Check = "Lay a straightedge from one counter across the saw table to the other. It should touch all three.",
                Caution = "Unplug the saw before you drill or bolt it down.",
            },
            new("Miter saw station", "Park the shop vac", "Park the shop vac in the open bay under the saw shelf.")
            {
                When = g.Saw, Adds = Vac, WorksOn = Vac,
            },
        ];

        // ---- number them ----
        var kept = defs.Where(x => x.When).ToList();
        int NumberOf(string title) => kept.FindIndex(x => x.Title == title) + 1;

        var stepOf = new Dictionary<string, int>(StringComparer.Ordinal);
        var steps = new List<AssemblyStep>();
        foreach (var (def, number) in kept.Select((x, i) => (x, i + 1)))
        {
            var added = def.Adds is null ? [] : parts.Where(def.Adds).ToList();
            foreach (var part in added)
                stepOf[part.Id] = number;

            var hardware = def.Hardware.Where(h => h.Count > 0).ToDictionary(h => h.Code, h => h.Count);
            steps.Add(new AssemblyStep
            {
                Number = number,
                TitleKey = def.Title.ToLowerInvariant().Replace(' ', '-'),
                Title = def.Title,
                View = FileCabinetWorkbenchV1.View,
                PartNumbers = [.. added.Select(p => p.PartNumber).Distinct().Order(StringComparer.Ordinal)],
                HardwareCodes = [.. hardware.Keys],
                HardwareCounts = hardware,
                Phase = def.Phase,
                // Only the second unit's words name other steps.
                Caption = def.Title == "Build the second unit"
                    ? $"Build the second unit the same way, steps {NumberOf("Build the base frame")} to {NumberOf("Slide in the cabinets")}, with another {(n > 1 ? $"{n} cabinets" : "cabinet")}."
                    : def.Caption,
                Check = def.Check,
                Caution = def.Caution,
                People = def.People,
                WorksOn = def.WorksOn is null ? [] : [.. parts.Where(def.WorksOn).Select(p => p.Id)],
            });
        }

        var totals = steps.SelectMany(s => s.HardwareCounts)
            .GroupBy(h => h.Key)
            .Select(h => new HardwareItem(h.Key, HardwareNames[h.Key], h.Sum(x => x.Value), HardwareUnit.Each))
            .ToList();

        return (steps, [.. parts.Select(p => p with { Step = stepOf[p.Id] })], totals);
    }
}
