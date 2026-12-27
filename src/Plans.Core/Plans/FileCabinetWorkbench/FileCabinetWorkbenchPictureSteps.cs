using Plans.Core.Engine;
using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Units;
using G = Plans.Core.Plans.FileCabinetWorkbench.FileCabinetWorkbenchGeometryV2;
using Plan = Plans.Core.Plans.FileCabinetWorkbench.FileCabinetWorkbenchV2;

namespace Plans.Core.Plans.FileCabinetWorkbench;

/// <summary>
/// The workbench's build from version 2 (FC-D61): one job a step, with the words a builder reads and what each step's
/// picture shows, at every size. The second box is built like the first, so it gets the same steps again.
/// </summary>
internal static class FileCabinetWorkbenchPictureSteps
{
    public const string FrameScrew = "exterior-screw-3-1-2in", PocketScrew = "pocket-screw-1-1-4in", LongScrew = "wood-screw-2in",
        Brad = "brad-1-1-4in", Cement = "contact-cement", Glue = "wood-glue", SawBolt = "saw-bolt";

    /// <summary>In the order the hardware list shows them.</summary>
    private static readonly HardwareItem[] Items =
    [
        new(FrameScrew, "#10 x 3 1/2 in exterior wood screws", 0, HardwareUnit.Each),
        new(PocketScrew, "#8 x 1 1/4 in coarse-thread pocket screws", 0, HardwareUnit.Each),
        new(LongScrew, "#8 x 2 in flat-head wood screws", 0, HardwareUnit.Each),
        new(Brad, "1 1/4 in brad nails (18 gauge)", 0, HardwareUnit.Each),
        new(Glue, "Wood glue", 1, HardwareUnit.Each),
        new(Cement, "Contact cement", 1, HardwareUnit.Each),
        new(SawBolt, "5/16 x 3 in hex bolt with two flat washers and a nylon lock nut", 0, HardwareUnit.Each),
    ];

    private const string Prepare = "Before you cut", Cutting = "Cut", Making = "Make the parts", Station = "Miter saw station";

    // Where new parts come in from.
    private static readonly Vec3 Above = new(0, 22, 0), InFront = new(0, 0, 40);

    private static readonly Vec3 Straight = new(0, 0, 1);

    /// <summary>The saw shelf's top edge while it is worked on, on two sawhorses out in front of the bench.</summary>
    private const decimal WorkOut = 34m;

    public static (List<AssemblyStep> Steps, List<Part> Parts, List<HardwareItem> Hardware) Build(
        G g, ReferenceValues reference, IReadOnlyList<Part> parts)
    {
        var letters = FileCabinetWorkbenchV1.Letters;
        var n = g.Cabinets;
        var (d, w) = (g.BoxDepth, g.BoxWidth);

        // ---- which parts ----
        static bool Is(Part p, string kind) => p.Id.Contains($"-{kind}", StringComparison.Ordinal);
        static bool In(Part p, int unit) => p.Id.StartsWith($"u{unit}-", StringComparison.Ordinal);
        static bool Base(Part p) => Is(p, "rail-") || Is(p, "cross-") || Is(p, "foot-");
        static bool Box(Part p) => Is(p, "side-") || Is(p, "bottom") || Is(p, "strip-") || p.Id.EndsWith("-top", StringComparison.Ordinal);
        static bool Counter(Part p) => p.Id[0] == 'u' && Is(p, "laminate");
        List<string> Ids(Func<Part, bool> which) => [.. parts.Where(which).Select(p => p.Id)];
        Part Get(string id) => parts.First(p => p.Id == id);
        string Letter(string id) => letters[Get(id).PartNumber];

        // ---- the words' values ----
        static string Cut(decimal inches) => InchFormatter.Format(inches);
        static string List(IReadOnlyList<string> items) =>
            items.Count < 2 ? string.Concat(items) : $"{string.Join(", ", items.SkipLast(1))} and {items[^1]}";
        static int Spaced(decimal length, decimal pitch) => Math.Max(2, (int)Math.Ceiling((length - 4) / pitch) + 1);
        string LettersOf(string kind) => string.Join(", ", parts.Where(p => In(p, 1) && Is(p, kind)).Select(p => letters[p.PartNumber]).Distinct());
        IEnumerable<string> Sizes(Func<Part, bool> which, Func<Part, string> size) => parts.Where(which)
            .GroupBy(p => letters[p.PartNumber]).OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => $"{k.Key} {size(k.First())}");

        var (side, bottom, rail, cross, mdf, endTrim, frontTrim, top) = (Letter("u1-side-left"), Letter("u1-bottom"), Letter("u1-rail-front"),
            Letter("u1-cross-left"), Letter("u1-mdf"), Letter("u1-trim-left"), LettersOf("trim-front"), LettersOf("laminate"));
        var strip = n > 1 ? Letter("u1-strip-front-1") : "";
        var crossLength = Get("u1-cross-left").Length;
        var inner = Enumerable.Range(1, n - 1).ToList();
        List<string> stripMarks = [.. inner.Select(k => Cut(g.StripOffset(k)))], frameMarks = [.. inner.Select(k => Cut(FrameMark(k)))];
        var feet = parts.Where(p => Is(p, "foot-")).ToList();
        var free = d - g.CabinetDepth;
        // Every sheet part as it is cut: the same layout the cut list shows.
        var sheets = new[] { g.Plywood, g.Mdf }.Select(stock => (Stock: stock, Name: stock == g.Mdf ? "MDF" : "Plywood",
            Packed: FewestSheets.Pack(stock, parts.Where(p => p.Role == PartRole.Cut && p.Stock == stock.Id)))).ToList();

        // ---- counts, for one box ----
        var joint = Spaced(d, 6);
        var (strips, legs) = (2 * (n - 1), feet.Count / g.Units);
        var brads = (g.Split ? 2 * Spaced(g.LeftHalf, 8) : Spaced(g.TopLength, 8)) + 2 * Spaced(d + g.TrimThickness, 8);

        // ---- the steps in order ----
        List<StepDef> defs =
        [
            new(Prepare, g.Units * n == 1 ? "Measure your cabinet" : "Measure your cabinets", g.Units * n == 1
                ? "Measure your cabinet, leaving out the drawer pulls. Same numbers? Carry on."
                : "Measure every cabinet, leaving out the drawer pulls, and use the largest of each number. Same numbers? Carry on.")
            {
                Key = "measure-cabinets", Picture = MeasuredCabinet(), WorksOn = p => p.Group == "u1-cabinet-1",
                Lines = [$"{Cut(g.CabinetWidth)} wide", $"{Cut(g.CabinetDepth)} deep", $"{Cut(g.CabinetHeight)} tall"],
                Check = "Different numbers? Change the cabinet size on the plan before you cut.",
            },
            new(Prepare, "Measure your saw",
                $"Measure your miter saw from the bottom of its base to the top of its table: {Cut(g.SawDrop)}. Same number? Carry on.")
            {
                Key = "measure-saw", When = g.Saw, WorksOn = p => p.Id == "saw-tool", Picture = g.Saw ? MeasuredSaw() : null,
                Check = "Different number? Change the saw drop on the plan before you cut.",
            },
            new(Cutting, "Rip the sheets", sheets.Any(s => s.Packed.Any(sheet => sheet.CrosscutFirst))
                ? "Where the layout in the cut list shows a line clear across a sheet, make that crosscut first. Then rip the plywood and MDF to the widths below. Many stores will make these cuts if you bring the layout."
                : "Rip the plywood and MDF sheets to the widths below, following the sheet layout in the cut list. Many stores will rip them for you if you bring the layout.")
            {
                Key = "rip-sheets", Picture = OnTheSheets(), WorksOn = p => p.Stock == g.Plywood.Id || p.Stock == g.Mdf.Id,
                Lines = [.. sheets.Select(s => $"{s.Name}: {List([.. s.Packed.SelectMany(x => x.Rips).Distinct().OrderDescending().Select(rip => Cut(Whole(rip, s.Stock)))])}")],
                Check = d * 2 == g.Plywood.ActualWidth ? $"Rip {Cut(d)} parts right down the middle. Both halves come out a hair under, which is fine." : null,
                Caution = "Support both sides of the cut and run the saw against a clamped straight board.",
            },
            new(Cutting, "Cut the cross pieces",
                $"Clamp a scrap block {Cut(crossLength)} from the blade as a stop. Slide the 2x4 along the fence until it touches the block, then cut. Cut all {parts.Count(p => Is(p, "cross-"))} cross pieces ({cross}) this way and they come out the same length, which keeps the base square.")
            {
                Key = "stop-block", Picture = StopBlock(), WorksOn = p => Is(p, "cross-"),
                Caution = "Let the blade stop before you lift it, so the cut piece doesn't catch.",
            },
            new(Cutting, "Cut the feet", feet.Count == 0 ? "" :
                $"Cut {feet.Count} feet ({letters[feet[0].PartNumber]}) from the 4x4, each {Cut(g.BaseTop)} long. Matching feet keep the counter level.")
            {
                Key = "cut-feet", When = feet.Count > 0, Picture = feet.Count > 0 ? FeetInARow() : null, WorksOn = p => Is(p, "foot-"),
                Caution = "Short blocks: clamp the piece to the fence and keep your hands clear of the blade.",
            },
            new(Cutting, "Miter the trim", "The trim wraps the counter like a picture frame, open at the back. Set the saw to 45 degrees and stand the 1x2 on edge against its fence. " + (g.Split
                ? $"Miter the outer end of each front trim half ({frontTrim}) and the front end of each end trim ({endTrim}), measuring along the longer side."
                : $"Miter both ends of the front trim ({frontTrim}) and only the front end of each end trim ({endTrim}), measuring along the longer side."))
            {
                Key = "miter-trim", Picture = TrimFromAbove(), WorksOn = p => Is(p, "trim-"),
                Lines = [.. Sizes(p => Is(p, "trim-"), p => Cut(p.Length))],
            },
            new(Cutting, "Cut the laminate", g.Split
                ? "Cut each laminate piece about 1/2\" over size, so you can trim it flush later. Keep the ends that meet in the middle square and clean."
                : "Cut each laminate piece 1/2\" bigger than its top both ways, so you can trim it flush later. Use a fine-tooth blade and cut it face down, so the good side doesn't chip.")
            {
                Key = "cut-laminate", Picture = LaminatePage(), WorksOn = p => Is(p, "laminate"),
                Lines = [.. Sizes(p => Is(p, "laminate"), p => $"{Cut(p.SheetBlank!.Width)} x {Cut(p.SheetBlank.Length)}")],
                Caution = "Wear eye protection.",
            },
            new(Making, "Drill the pocket holes",
                "Set the pocket hole jig for 3/4\" stock and drill the steep, hidden screw holes below. On the sides, start 2\" in from the corners and space them evenly.")
            {
                Key = "pocket-holes", Picture = PocketHoles(), WorksOn = p => Is(p, "side-") || Is(p, "strip-"),
                Lines =
                [
                    $"Each side ({side}): {joint} along the top and bottom edges, inside face",
                    .. n > 1 ? [$"Each strip ({strip}): 2 at both ends, on one face"] : Array.Empty<string>(),
                ],
                Check = "Lay the parts out. Every hole should be on a face that ends up hidden.",
            },
            new(Making, n == 2 ? "Mark the strip line" : "Mark the strip lines", $"The box tops and bottoms are the same piece ({bottom}). Pencil \"left\" on one end of each" + (n == 2
                ? $" and square a line across the inside face, {List(stripMarks)} from that end."
                : ", measure from that end and square a line across the inside face at each mark below."))
            {
                Key = "mark-strips", When = n > 1, Picture = n > 1 ? StripLines() : null, WorksOn = p => Is(p, "bottom") || p.Id.EndsWith("-top", StringComparison.Ordinal),
                Lines = n > 2 ? [.. stripMarks] : [],
                Check = n == 2
                    ? "The line is for the strip's left face. The strip covers the far side of it."
                    : "Each line is for a strip's left face. The strip covers the far side of it.",
            },
            .. OneBox(1),
            .. g.Saw ? OneBox(2) : [],
            .. g.Saw ? SawStation() : [],
        ];

        var numbers = defs.Where(x => x.When).Select((x, i) => (x.Key, Number: i + 1)).ToDictionary(x => x.Key, x => x.Number);
        var (steps, numbered, hardware) = StepListBuilder.Build(parts, defs.Select(x => x with
        {
            Caption = x.Caption.Replace("#cement", $"{numbers["cement"]}", StringComparison.Ordinal)
                .Replace("#flush-trim", $"{numbers["flush-trim"]}", StringComparison.Ordinal),
            View = x.Picture?.View,
        }), Items);
        return ([.. steps.Select(s => s with { PartNumbers = [.. s.PartNumbers.Order(StringComparer.Ordinal)] })], numbered, hardware);

        // ---- one box, from its base to its cabinets ----
        StepDef[] OneBox(int unit)
        {
            var (first, x0) = (unit == 1, g.UnitX(unit - 1));
            string Phase(string name) => first ? name : "Build the second box";
            string Key(string name) => first ? name : $"second-{name}";
            Func<Part, bool> Mine(string kind) => p => In(p, unit) && Is(p, kind);
            bool Tops(Part p) => In(p, unit) && p.Id.EndsWith("-top", StringComparison.Ordinal);
            var gone = first ? [] : Ids(p => In(p, 1));   // the first box is out of the picture until both are done
            List<string> noBase = [.. gone, .. Ids(p => In(p, unit) && Base(p))];
            var gauge = Ids(p => p.Group == $"u{unit}-cabinet-1");

            PlanExtent Around(decimal low = 0, decimal? high = null, decimal back = 0, decimal? front = null) =>
                Room(x0 - 0.75m, x0 + w + 0.75m, low, high ?? g.CounterHeight, back, front ?? g.OverallDepth);
            // The box stands on the floor until it goes on its base.
            PictureMove OnFloor() => new(Ids(p => In(p, unit) && Box(p)), new(0, -g.BaseTop, 0));
            // Its front right corner, close up.
            var corner = Room(x0 + w - 19.25m, x0 + w + 0.75m, g.CounterHeight - 11, g.CounterHeight + 1, g.OverallDepth - 14, g.OverallDepth);

            return
            [
                new(Phase("Build the base"), "Build the base frame",
                    $"Set two base rails ({rail}) on edge on a flat floor with a cross piece ({cross}) between them at each end. " + n switch
                    {
                        1 => "Drive two 3 1/2\" screws through the rail into each end of both cross pieces.",
                        2 => $"Center the third {List(frameMarks)} from the left end, then drive two 3 1/2\" screws through the rail into every cross piece end.",
                        _ => "Center the others on the marks below, then drive two 3 1/2\" screws through the rail into every cross piece end.",
                    })
                {
                    Key = Key("base-frame"), Adds = p => In(p, unit) && (Is(p, "rail-") || Is(p, "cross-")),
                    Lines = n > 2 ? [.. frameMarks] : [], Hardware = [(FrameScrew, 4 * (n + 1))],
                    Check = "Measure both diagonals. They should match within 1/8\".",
                    Picture = new()
                    {
                        View = Look(0.5, 0.62), From = Above, Hides = gone, Free = first, Focus = Around(high: 5, front: g.BaseDepth),
                        Moves = [new(Ids(p => In(p, unit) && Base(p) && !Is(p, "foot-")), new(0, g.RailHeight - g.BaseTop, 0))],
                        Marks = [.. inner.Select(k => (At: x0 + FrameMark(k), Text: frameMarks[k - 1]))
                            .Select(m => Pencil(new(m.At, g.RailHeight + 0.05m, 0), new(m.At, g.RailHeight + 0.05m, g.BaseDepth + 1.25m), m.Text))],
                    },
                },
                new(Phase("Build the base"), "Screw in the feet", feet.Count == 0 ? "" :
                    $"Turn the frame upside down and stand a foot ({letters[feet[0].PartNumber]}) in each inside corner, flat on the floor. Drive two 3 1/2\" screws through the rail and two through the cross piece into each foot.")
                {
                    Key = Key("feet"), When = feet.Count > 0, Adds = Mine("foot-"), Hardware = [(FrameScrew, 4 * legs)],
                    Lines = legs > 4 ? [$"Middle feet: two more beside the {new[] { "first", "second", "third", "fourth" }[n / 2]} cross piece from the left, one at each rail"] : [],
                    Check = "Turn it over where the bench will go. It should sit flat without rocking.",
                    Picture = new()
                    {
                        View = Look(0.5, 0.62), From = Above, Hides = gone, Free = first, Focus = Around(high: g.BaseTop + 2, front: g.BaseDepth),
                        Moves = [new(Ids(p => In(p, unit) && Base(p)), default, new(Axis.X, new(0, g.BaseTop / 2, g.BaseDepth / 2), 180))],
                    },
                },
                new(Phase("Build the box"), "Join the sides to the bottom",
                    $"Stand the bottom ({bottom}) and two sides ({side}) on their back edges, so the floor lines them up. Glue a side to the bottom's inside face at each end, flush with the end. Drive {joint} pocket screws through each side into the bottom, then tip the box upright.")
                {
                    Key = Key("box-sides"), Adds = p => In(p, unit) && (Is(p, "side-") || Is(p, "bottom")),
                    Hardware = [(PocketScrew, 2 * joint)], Uses = [Glue],
                    Check = "Hold a framing square in each corner. The parts should meet square.",
                    Picture = new()
                    {
                        View = Look(0.5, 0.5), From = Above, Hides = noBase, Focus = Around(high: d, back: 3, front: g.SideHeight + 3),
                        Moves =
                        [
                            Lying("bottom", Above), Lying("side-left", new(-14, 0, 0)), Lying("side-right", new(14, 0, 0)),
                        ],
                    },
                },
                new(Phase("Build the box"), "Set in the strips",
                    $"Slide a file cabinet in against the left side ({side}). Glue a strip ({strip}) flush with the front and one flush with the back, left faces on the {(n == 2 ? "line" : "first line")}, 1/8\" off the cabinet. With the holes facing right, drive two pocket screws through each {(n == 2 ? "strip " : "")}into the bottom."
                    + (n == 2 ? "" : " Move the cabinet over for the next pair."))
                {
                    Key = Key("box-strips"), When = n > 1, Adds = Mine("strip-"), Hardware = [(PocketScrew, 2 * strips)], Uses = [Glue],
                    Check = "Slide the cabinet into every bay. It should fit and move freely, with each strip square to the bottom.",
                    Picture = new()
                    {
                        View = Look(0.5, 0.42), From = Above, Hides = noBase, Focus = Around(high: g.SideHeight + 5),
                        // The gauge: against the left side, not in the middle of its bay.
                        Moves = [OnFloor(), new(gauge, new(-FileCabinetWorkbenchGeometry.Clearance, -g.BaseTop, 0)) { From = InFront }],
                    },
                },
                new(Phase("Build the box"), "Screw on the top",
                    $"Glue the top edges of the sides{(n > 1 ? " and strips" : "")} and lay the top ({bottom}) on them, {(n > 1 ? "\"left\" at the left and " : "")}flush all round. Drive a pocket screw up through every hole into the top.")
                {
                    Key = Key("box-top"), Adds = Tops, Hardware = [(PocketScrew, 2 * joint + 2 * strips)], Uses = [Glue],
                    Check = "Measure both diagonals of the front. They should match within 1/8\".",
                    Picture = new()
                    {
                        View = Look(0.5, 0.42), From = Above, Hides = noBase, Focus = Around(high: g.SideHeight + 5), Moves = [OnFloor()],
                    },
                },
                new(Phase("Build the box"), "Fix the box to the base",
                    $"With a helper, lift the box onto the base, flush at the back and both ends. Drive two 2\" screws down through the bottom into each rail{(n > 1 ? " in every bay" : "")}.")
                {
                    Key = Key("box-on-base"), People = 2, WorksOn = p => In(p, unit) && Box(p), Hardware = [(LongScrew, 4 * n)],
                    Check = $"The base should stop {Cut(FileCabinetWorkbenchGeometry.ToeKick)} short of the box's front. That leaves room for your toes.",
                    Picture = new()
                    {
                        View = Look(0.95, 0.2), Hides = gone, Focus = Around(high: g.SideTop + 2),
                        Marks = [new(new(x0 + w, g.BaseTop - 1.6m, g.BaseDepth), new(x0 + w, g.BaseTop - 1.6m, d), Cut(FileCabinetWorkbenchGeometry.ToeKick))],
                    },
                },
                new(Phase("Make the counter"), "Glue down the MDF top",
                    $"Spread glue on the box top ({bottom}), set the MDF top ({mdf}) on it, flush all round, and clamp it down. From inside {(n == 1 ? "the box" : "each bay")}, drive four pocket screws straight up into the MDF, one near each corner.")
                {
                    Key = Key("mdf-top"), Adds = Mine("mdf"), Hardware = [(PocketScrew, 4 * n)], Uses = [Glue],
                    Check = "Run a hand over the MDF. A bump you can feel will show through the laminate.",
                    Picture = new() { View = Look(0.55, 0.42), From = Above, Hides = gone, Focus = Around(low: Math.Min(g.BaseTop, 7)) },
                },
                new(Phase("Make the counter"), "Nail on the trim", g.Split
                    ? $"Glue and nail the front trim halves ({frontTrim}) across the front, tight in the middle, and an end trim ({endTrim}) on each end. Keep the tops flush with the MDF, the nails about 8\" apart and the back bare."
                    : $"Glue and nail the front trim ({frontTrim}) across the front and an end trim ({endTrim}) on each end, tops flush with the MDF. Close the miters, space the nails about 8\" apart and leave the back bare.")
                {
                    Key = Key("trim"), Adds = Mine("trim-"), Hardware = [(Brad, brads)], Uses = [Glue],
                    Check = "Slide a straightedge across each joint. It should pass without catching.",
                    Picture = new()
                    {
                        View = Look(0.62, 0.42), Hides = gone, Focus = g.Split ? Around(low: g.BaseTop + 8) : corner,
                        Moves =
                        [
                            new(Ids(Mine("trim-front")), default) { From = new(0, 0, 16) },
                            new(Ids(Mine("trim-left")), default) { From = new(-14, 0, 0) }, new(Ids(Mine("trim-right")), default) { From = new(14, 0, 0) },
                        ],
                    },
                },
                new(Phase("Make the counter"), "Spread the contact cement",
                    $"Brush contact cement on the MDF, the top of the trim and the back of {(g.Split ? "both laminate halves" : "the laminate")} ({top}). Let it all dry until it no longer sticks to a knuckle.")
                {
                    Key = Key("cement"), WorksOn = p => In(p, unit) && (Is(p, "mdf") || Is(p, "trim-") || Is(p, "laminate")), Uses = [Cement],
                    Caution = "Open the garage door and keep flames and pilot lights away.",
                    Picture = new()
                    {
                        View = Look(0.55, 0.36), From = Above, Hides = gone, Focus = Around(high: g.CounterHeight + 16),
                        Moves = [new(Ids(Mine("laminate")), new(0, 15, 0))],
                    },
                },
                new(Phase("Make the counter"), "Lay the laminate", g.Split
                    ? "Lay dowels across the top, then set the first half on them with its clean end on the middle and the second tight against it. Pull the dowels out and roll both down hard with a J-roller, middle out."
                    : $"Lay dowels across the top and set the laminate ({top}) on them, hanging over all round. Pull the dowels out from the middle, then roll it down hard with a J-roller, middle out.")
                {
                    Key = Key("laminate"), Adds = Mine("laminate"),
                    Check = "Tap the top all over. A hollow sound is a loose spot: roll it again, harder.",
                    Caution = "Contact cement grabs on first touch. Line the laminate up before you pull a dowel.",
                    Picture = new()
                    {
                        View = Look(0.55, 0.42), From = InFront, Hides = gone, Focus = Around(front: g.OverallDepth + 7), Props = Dowels(unit),
                        Moves = [new(Ids(Mine("laminate")), new(0, Dowel, 0))],
                    },
                },
                new(Phase("Make the counter"), "Trim the laminate flush",
                    "Run a router with a flush-trim bit round the edge, its bearing riding on the trim and the back of the MDF. Then ease the sharp edge with a file.")
                {
                    Key = Key("flush-trim"), WorksOn = Mine("laminate"),
                    Caution = "Wear eye protection, and feed the router counterclockwise round the outside.",
                    Picture = new() { View = Look(0.62, 0.42), Hides = gone, Focus = corner },
                },
                new(Phase("Add the cabinets"), n == 1 ? "Slide in the cabinet" : "Slide in the cabinets",
                    $"With a helper, slide {(n == 1 ? "the cabinet into its bay" : "a cabinet into each bay")}, its front flush with the front of the box."
                    + (free > 0 ? $" That leaves {Cut(free)} free behind {(n == 1 ? "it" : "each one")}." : ""))
                {
                    Key = Key("cabinets-in"), People = 2, Adds = Mine("cabinet-"),
                    Check = $"Open every drawer. None should touch the {(n == 1 ? "sides" : "strips")} or the trim.",
                    Picture = new() { View = Look(0.5, 0.26), From = InFront, Hides = gone, Focus = Around() },
                },
            ];

            // On its back edges on the floor, the bottom toward the reader.
            PictureMove Lying(string kind, Vec3 from) =>
                new(Ids(Mine(kind)), new(0, 0, g.BaseTop + g.SideHeight + 3), new(Axis.X, default, -90)) { From = from };
        }

        // ---- the saw between the boxes ----
        StepDef[] SawStation()
        {
            var (shelf, band, cleat) = (Letter("station-shelf"), Letter("station-band"), Letter("station-cleat-left"));
            var (left, right) = (g.TrimThickness + w, g.TrimThickness + w + g.StationWidth);
            var width = Cut(g.StationWidth);
            var others = Ids(p => p.Id[0] == 'u' || Is(p, "cleat-"));
            var middle = (left + right) / 2;

            PlanExtent Gap(decimal spare = 8, decimal low = 0, decimal? high = null) =>
                Room(left - spare, right + spare, low, high ?? g.CounterHeight, 0, g.OverallDepth);
            // On the sawhorses, out in front.
            StepPicture OnSawhorses(params string[] ids) => new()
            {
                View = Look(0.55, 0.4), From = Above, Hides = others, Props = Sawhorses(),
                Moves = [new(ids, new(0, reference.Tools[Plan.Sawhorse].Footprint.Height - g.ShelfBottom, WorkOut))],
                Focus = Room(left - 4, right + 4, 0, 36, WorkOut - 1, WorkOut + g.OverallDepth + 3),
            };

            return
            [
                new(Station, "Set the boxes apart",
                    $"With a helper, set the second box {width} from the first, fronts in line. Stand the saw shelf ({shelf}) in the gap as a spacer, its {width} side across, then lift it out.")
                {
                    Key = "set-apart", People = 2, WorksOn = p => p.Id == "station-shelf",
                    Check = "Lay a long straight board and a level across both counters. It should read level; shim under a base where it doesn't.",
                    Picture = new()
                    {
                        View = Look(0.32, 0.24), From = Above, Focus = Room(0, g.OverallLength, 0, g.CounterHeight, 0, g.OverallDepth),
                        Moves = [new(["station-shelf"], new(0, 0, g.ShelfBottom + g.OverallDepth - 5), new(Axis.X, default, -90))],
                        Marks = [new(new(left, d + 1.5m, g.OverallDepth), new(right, d + 1.5m, g.OverallDepth), width)],
                    },
                },
                new(Station, "Mark the shelf lines",
                    $"On the two sides ({side}) that face the gap, mark a level line {Cut(g.CleatLine)} up from the underside of the box. The cleats go under it, so the saw's table lands level with the counter.")
                {
                    Key = "shelf-lines", WorksOn = p => p.Id is "u1-side-right" or "u2-side-left",
                    Picture = new()
                    {
                        View = Look(0.42, 0.2), Focus = Gap(),
                        Marks =
                        [
                            Pencil(new(left + 0.05m, g.ShelfBottom, 0), new(left + 0.05m, g.ShelfBottom, d)),
                            Pencil(new(right - 0.05m, g.ShelfBottom, 0), new(right - 0.05m, g.ShelfBottom, d)),
                            new(new(left + 0.05m, g.BaseTop, d - 5), new(left + 0.05m, g.ShelfBottom, d - 5), Cut(g.CleatLine)),
                        ],
                    },
                },
                new(Station, "Screw on the cleats",
                    $"Glue a cleat ({cleat}) on edge under each line, its top on the line and its ends flush front and back. Drive 2\" screws through it into the side, {joint} in each cleat.")
                {
                    Key = "cleats", Adds = p => Is(p, "cleat-"), Hardware = [(LongScrew, 2 * joint)], Uses = [Glue],
                    Caution = "Use 2\" screws here. Longer ones come through the side into the cabinet bay.",
                    Picture = new()
                    {
                        View = Look(0.42, 0.2), Focus = Gap(),
                        Moves = [new(["station-cleat-left"], default) { From = new(10, 0, 0) }, new(["station-cleat-right"], default) { From = new(-10, 0, 0) }],
                    },
                },
                new(Station, "Nail on the shelf band",
                    $"Lay the saw shelf ({shelf}) on sawhorses, where you can reach all round it. Glue and nail the shelf band ({band}) along its front edge, top flush with the shelf.")
                {
                    Key = "band", Adds = p => p.Id == "station-band", WorksOn = p => p.Id == "station-shelf",
                    Hardware = [(Brad, Spaced(g.StationWidth, 8))], Uses = [Glue], Picture = OnSawhorses("station-shelf", "station-band"),
                },
                new(Station, "Laminate the shelf",
                    $"Cement, lay and trim the shelf laminate ({Letter("station-laminate")}) the way you did the counter: repeat steps #cement to #flush-trim. It covers the shelf and the top of its band.")
                {
                    Key = "shelf-laminate", Adds = p => p.Id == "station-laminate", WorksOn = p => p.Id == "station-shelf", Uses = [Cement],
                    Check = "Tap the shelf all over. A hollow sound is a loose spot: roll it again, harder.",
                    Caution = "Open the garage door and keep flames and pilot lights away.",
                    Picture = OnSawhorses("station-shelf", "station-band", "station-laminate"),
                },
                new(Station, "Fit the saw shelf",
                    $"Set the saw shelf ({shelf}) on the cleats ({cleat}), flush front and back. Drive 2\" screws down through the shelf, 3 into each cleat, and countersink them.")
                {
                    Key = "fit-shelf", Adds = p => p.Id == "station-shelf", Hardware = [(LongScrew, 6)],
                    Check = "Lay a level on the shelf. It should read level both ways.",
                    Picture = new() { View = Look(0.42, 0.36), From = Above, Focus = Gap() },
                },
                new(Station, "Drill for the saw",
                    "Center the saw on the shelf and pencil through the 4 holes in its base. Lift it off and drill a 3/8\" hole on each mark.")
                {
                    Key = "drill-saw", WorksOn = p => p.Id is "saw-tool" or "station-shelf",
                    Caution = "Unplug the saw before you move or drill near it.",
                    Picture = new()
                    {
                        View = Look(0.42, 0.42), From = Above, Focus = Gap(low: g.ShelfBottom - 6, high: g.ShelfSurface + 44),
                        Moves = [new(["saw-tool"], new(0, 20, 0))],
                        Marks = [.. from x in new[] { middle - 8.5m, middle + 8.5m } from z in new[] { 8.5m, 19.5m } from mark in SawHole(x, z) select mark],
                    },
                },
                new(Station, "Bolt down the saw",
                    "Set the saw back over its holes and push a 5/16\" x 3\" bolt with a washer down through each. Under the shelf, add a washer and tighten a lock nut on each bolt.")
                {
                    Key = "bolt-saw", Adds = p => p.Id == "saw-tool", Hardware = [(SawBolt, 4)],
                    Check = "Lay a straightedge from one counter across the saw table to the other. It should touch all three. If it doesn't, shim the saw's corners with playing cards until it does.",
                    Picture = new() { View = Look(0.25, 0.2), From = Above, Focus = Gap(spare: 16, low: g.ShelfBottom - 6, high: g.ShelfSurface + 25) },
                },
                new(Station, "Park the shop vac", "Roll the shop vac into the open bay under the saw shelf.")
                {
                    Key = "park-vac", Adds = p => p.Id == "vac-tool", Picture = new() { View = Look(0.5, 0.24), From = InFront },
                },
            ];

            IEnumerable<PictureMark> SawHole(decimal x, decimal z)
            {
                var y = g.ShelfSurface + 0.05m;
                yield return Pencil(new(x - 1, y, z), new(x + 1, y, z));
                yield return Pencil(new(x, y, z - 1), new(x, y, z + 1));
                yield return Pencil(new(x, y, z), new(x, y + 9, z));
            }

            List<Part> Sawhorses()
            {
                var size = reference.Tools[Plan.Sawhorse].Footprint;
                return [.. new[] { -8.5m, 8.5m }.Select((x, i) => ToolPart.Place(reference, Plan.Sawhorse,
                    new(middle + x - size.Width / 2, 0, WorkOut + (d - size.Depth) / 2), $"sawhorse-{i + 1}", "X-90", "Sawhorse", AssembleStyle.Drop, step: 0))];
            }
        }

        decimal FrameMark(int k) => g.CrossOffset(k) + g.RailThickness / 2;

        // ---- pictures of the cutting ----

        StepPicture MeasuredCabinet()
        {
            var body = Get("u1-cabinet-1-body").Min;
            var (l, r, back, front) = (body.X, body.X + g.CabinetWidth, body.Z, body.Z + g.CabinetDepth);
            return new()
            {
                View = Look(0.5, 0.24), Moves = [new(Ids(p => p.Group == "u1-cabinet-1"), new(0, -body.Y, 0))],
                Focus = Room(l - 5, r + 3, -2, g.CabinetHeight, back, front + 4),
                Marks =
                [
                    new(new(l, 0, front + 3), new(r, 0, front + 3), Cut(g.CabinetWidth)),
                    new(new(l - 2.5m, 0, front), new(l - 2.5m, g.CabinetHeight, front), Cut(g.CabinetHeight)),
                    new(new(r + 2.5m, 0, back), new(r + 2.5m, 0, front), Cut(g.CabinetDepth)),
                ],
            };
        }

        StepPicture MeasuredSaw()
        {
            var saw = Get("saw-tool");
            var (x, z) = (saw.Min.X + saw.Size.X / 2, saw.Min.Z + reference.Tools[Plan.Saw].Points["table"].Z);
            var side = x - 12.5m;
            return new()
            {
                View = Look(0.42, 0.16), Moves = [new([saw.Id], new(0, -saw.Min.Y, 0))],
                Focus = Room(x - 21, x + 13, -1, saw.Size.Y + 2, saw.Min.Z, saw.Min.Z + saw.Size.Z),
                Marks =
                [
                    Pencil(new(x + 11, g.SawDrop, z + 10), new(side, g.SawDrop, z + 10)),
                    new(new(side, 0, z + 10), new(side, g.SawDrop, z + 10), Cut(g.SawDrop)),
                ],
            };
        }

        // Every sheet with its parts on it, as the cut list lays them out.
        StepPicture OnTheSheets()
        {
            const decimal apartX = 104m, apartY = 58m, thick = 0.75m;
            var all = sheets.SelectMany(s => s.Packed.Select((sheet, i) => (s.Stock, s.Name, sheet.Parts, First: i == 0))).ToList();
            var across = all.Count > 2 ? 2 : 1;
            var props = new List<Part>();
            var names = new List<PictureMark>();
            foreach (var (sheet, i) in all.Select((sheet, i) => (sheet, i)))
            {
                var (x, y) = (i % across * apartX, -(i / across) * apartY);
                var look = sheet.Stock == g.Mdf ? Appearance.Mdf : Appearance.Sheet;
                props.Add(Prop($"sheet-{i + 1}", sheet.Name, new(x, y - sheet.Stock.ActualWidth, -0.25m),
                    new(sheet.Stock.LengthsAvailable.Max(), sheet.Stock.ActualWidth, 0.25m), look));
                names.Add(Pencil(new(x, y + 3, thick), new(x, y + 3, thick), sheet.Name));
                props.AddRange(sheet.Parts.Select((p, k) =>
                    Prop($"sheet-{i + 1}-{k + 1}", "Part on its sheet", new(x + p.At!.Along, y - p.At.Across - p.Width, 0), new(p.Length, p.Width, thick), look)
                        with { Letter = letters[p.PartNumber] }));
            }

            var rows = (all.Count + across - 1) / across;
            return new()
            {
                View = Straight, Props = props, Marks = names,
                Focus = Room(0, across * apartX - 8, 10 - rows * apartY, 6, -1, 1),
            };
        }

        // One cross piece against the stop on the saw's table, the ones already cut stacked in front. The blade is at x 0.
        StepPicture StopBlock()
        {
            var saw = reference.Tools[Plan.Saw];
            var table = saw.Points["table"];
            var (deck, high, deep) = (table.Y, g.RailThickness, g.RailHeight);
            Part Wood(string id, string name, decimal x, decimal y, decimal z, decimal long_, string? letter = null) =>
                Prop(id, name, new(x, y, z - deep / 2), new(long_, high, deep), Appearance.Lumber) with { Letter = letter };
            // A rest at table height each side: a board on two legs.
            IEnumerable<Part> Rest(string id, decimal x)
            {
                yield return Prop($"{id}-top", "Rest", new(x, deck - 0.75m, -4), new(15, 0.75m, 8), Appearance.Sheet);
                yield return Prop($"{id}-leg-1", "Rest", new(x + 0.75m, 0, -4), new(1.5m, deck - 0.75m, 8), Appearance.Sheet);
                yield return Prop($"{id}-leg-2", "Rest", new(x + 12.75m, 0, -4), new(1.5m, deck - 0.75m, 8), Appearance.Sheet);
            }

            var stop = crossLength + 0.0625m;
            var count = parts.Count(p => Is(p, "cross-"));
            return new()
            {
                View = Look(0.3, 0.42),
                Focus = Room(-30, crossLength + 9, 0, saw.Footprint.Height, -table.Z, 29),
                Props =
                [
                    ToolPart.Place(reference, saw.Id, new(-table.X, 0, -table.Z), "stop-saw", "X-91", "Miter saw", AssembleStyle.Drop, step: 0),
                    .. Rest("stop-rest-left", -29.5m), .. Rest("stop-rest-right", crossLength - 6),
                    Wood("stop-stock", "2x4", -30.0625m, deck, 0, 30), Wood("stop-piece", "Cross piece", 0.0625m, deck, 0, crossLength, cross),
                    Wood("stop-block", "Stop block", stop, deck, 0, 5),
                    // Its clamp: a jaw over the block, one under the rest, the bar between them and the screw.
                    Clamp("stop-clamp-over", 2, deck + high, -1.5m, 1, 0.5m, 5.5m), Clamp("stop-clamp-bar", 2, deck - 3, 4, 1, 5, 0.5m),
                    Clamp("stop-clamp-under", 2, deck - 3, 0, 1, 0.5m, 4), Clamp("stop-clamp-screw", 2.25m, deck - 3.5m, 0.25m, 0.5m, 2.75m, 0.5m),
                    .. Enumerable.Range(0, count - 1).Select(i => Wood($"stop-cut-{i + 1}", "Cross piece", 6, i / 4 * high, 15 + 3.75m * (i % 4), crossLength)),
                ],
                Marks = [new(new(0, deck + 0.05m, 6), new(crossLength, deck + 0.05m, 6), Cut(crossLength))],
            };

            Part Clamp(string id, decimal x, decimal y, decimal z, decimal sx, decimal sy, decimal sz) =>
                Prop(id, "Clamp", new(stop + x, y, z), new(sx, sy, sz), Appearance.ReferenceBody);
        }

        StepPicture FeetInARow()
        {
            const decimal apart = 6.25m;
            return new()
            {
                View = Look(0.35, 0.22),
                Moves = [.. feet.Select((p, i) => new PictureMove([p.Id], new(i * apart - p.Min.X, 0, -p.Min.Z)))],
                Focus = Room(-10, (feet.Count - 1) * apart + g.FootSize + 3, -3, g.BaseTop + 3, 0, g.FootSize),
                Marks = [new(new(-2.5m, 0, g.FootSize), new(-2.5m, g.BaseTop, g.FootSize), Cut(g.BaseTop))],
            };
        }

        // The counter seen from above, its trim pulled away on three sides, so it shows which ends are mitered.
        StepPicture TrimFromAbove()
        {
            const decimal out_ = 3.5m;
            var x0 = g.UnitX(0);
            var trims = parts.Where(p => p.Id.StartsWith("u1-trim-front", StringComparison.Ordinal)).ToList();
            var (low, right) = (-d - g.TrimThickness - out_ - 2.5m, x0 + w + out_ + 3);
            var ends = Get("u1-trim-right");
            // Tipped up to face the reader: the back edge on top.
            PictureMove Up(string id, decimal x, decimal y, decimal z = 0) => new([id], new(x, y, z - g.MdfTopY), new(Axis.X, default, 90));
            decimal Shift(int i) => trims.Count == 1 ? 0 : i == 0 ? -1.5m : 1.5m;
            return new()
            {
                View = Straight,
                Moves =
                [
                    Up("u1-mdf", 0, 0, -1), Up("u1-trim-left", -out_, 0), Up("u1-trim-right", out_, 0),
                    .. trims.Select((p, i) => Up(p.Id, Shift(i), -out_)),
                ],
                Marks =
                [
                    .. trims.Select((p, i) => new PictureMark(new(p.Min.X + Shift(i), low, 1), new(p.Min.X + Shift(i) + p.Length, low, 1), Cut(p.Length))),
                    new(new(right, -ends.Length, 1), new(right, 0, 1), Cut(ends.Length)),
                    Words(x0 + 1, 2.5m, "Back edge, no trim"), Words(x0 + 1, -d + 3, "45 degrees"),
                ],
                Focus = Room(-out_ - 2, right + 5, low - 3, 5, -2, 2),
            };
        }

        // The laminate pieces laid out as they come off the saw.
        StepPicture LaminatePage()
        {
            var moves = new List<PictureMove>();
            var (x, y, row, wide) = (0m, 0m, 0m, 0m);
            foreach (var p in parts.Where(p => Is(p, "laminate")))
            {
                if (x > 0 && x + p.Size.X > 104)
                    (x, y, row) = (0, y - row - 5, 0);
                moves.Add(new([p.Id], new(x - p.Min.X, y, -p.Min.Y), new(Axis.X, default, 90)));
                (x, row) = (x + p.Size.X + 5, Math.Max(row, p.Size.Z));
                wide = Math.Max(wide, x - 5);
            }

            return new() { View = Straight, Moves = moves, Focus = Room(-2, wide + 2, y - row - 2, 2, -1, 1) };
        }

        // One side and one strip with their holes, the faces that end up hidden toward the reader.
        StepPicture PocketHoles()
        {
            var ls = g.StripLength;
            var marks = new List<PictureMark>();
            void Hole(decimal x, decimal from, decimal to) =>
                marks.AddRange([Pencil(new(x - 0.3m, from, 1), new(x - 0.3m, to, 1)), Pencil(new(x + 0.3m, from, 1), new(x + 0.3m, to, 1)),
                    Pencil(new(x - 0.3m, from, 1), new(x + 0.3m, from, 1)), Pencil(new(x - 0.3m, to, 1), new(x + 0.3m, to, 1))]);
            void Ends(decimal x)
            {
                Hole(x, 0.6m, 2.1m);
                Hole(x, ls - 2.1m, ls - 0.6m);
            }

            for (var i = 0; i < joint; i++)
                Ends(2 + i * (d - 4) / (joint - 1));
            var right = d;
            if (n > 1)
            {
                Ends(d + 7);
                Ends(d + 9);
                right = d + 10;
            }

            marks.Add(Words(1, ls + 2.5m, "Inside face"));
            return new()
            {
                View = Straight, Marks = marks, Focus = Room(-1, right + 1, -1, ls + 5, -1, 1),
                Moves = [Turned("u1-side-left", 0), .. n > 1 ? [Turned("u1-strip-front-1", d + 6)] : Array.Empty<PictureMove>()],
            };

            // Seen from inside the box: its front edge on the left.
            PictureMove Turned(string id, decimal x)
            {
                var p = Get(id);
                return new([id], new(x + p.Min.Z + p.Size.Z, -p.Min.Y, -p.Min.X), new(Axis.Y, default, -90));
            }
        }

        // A box bottom from above, a line across it for every strip.
        StepPicture StripLines()
        {
            var x0 = g.UnitX(0);
            return new()
            {
                View = Straight, Moves = [new(["u1-bottom"], new(-x0, 0, -g.BaseTop - g.P), new(Axis.X, default, 90))],
                Marks =
                [
                    .. inner.Select(k => Pencil(new(g.StripOffset(k), -d, 0.25m), new(g.StripOffset(k), 1.5m, 0.25m), stripMarks[k - 1])),
                    Words(0.5m, -d / 2, "left"),
                ],
                Focus = Room(0, w, -d, 6, -1, 1),
            };
        }

        List<Part> Dowels(int unit)
        {
            var count = Math.Max(3, (int)Math.Round(w / 14));
            return
            [
                .. Enumerable.Range(0, count).Select(i => Prop($"u{unit}-dowel-{i + 1}", "Dowel",
                    new(g.UnitX(unit - 1) + (i + 0.5m) * w / count - Dowel / 2, g.MdfTopY, -1), new(Dowel, Dowel, d + 9), Appearance.Lumber)
                    with { Shape = PartShape.Cylinder }),
            ];
        }
    }

    private const decimal Dowel = 0.75m;

    /// <summary>A rip's width as it is measured: half a sheet counts as whole, though the saw takes a hair of it.</summary>
    private static decimal Whole(decimal rip, StockSpec stock) =>
        rip * 2 + BoardLayouter.Kerf == stock.ActualWidth ? stock.ActualWidth / 2 : rip;

    private static PictureMark Pencil(Vec3 from, Vec3 to, string text = "") => new(from, to, text, Measure: false);

    /// <summary>Words on a flat drawing, starting at a point.</summary>
    private static PictureMark Words(decimal x, decimal y, string text) => Pencil(new(x, y, 1), new(x, y, 1), text);

    private static PlanExtent Room(decimal left, decimal right, decimal low, decimal high, decimal back, decimal front) =>
        new(new(left, low, back), new(right - left, high - low, front - back));

    /// <summary>A camera direction from how far round it is to the right and how far up, in radians.</summary>
    private static Vec3 Look(double round, double up) => new(
        Math.Round((decimal)(Math.Sin(round) * Math.Cos(up)), 3), Math.Round((decimal)Math.Sin(up), 3), Math.Round((decimal)(Math.Cos(round) * Math.Cos(up)), 3));

    /// <summary>A piece drawn for one step only; its longest side is its length.</summary>
    private static Part Prop(string id, string name, Vec3 min, Vec3 size, Appearance look)
    {
        var by = Enum.GetValues<Axis>().OrderByDescending(size.Along).ToArray();
        PartDimension On(Axis axis) => axis == by[0] ? PartDimension.Length : axis == by[1] ? PartDimension.Width : PartDimension.Thickness;
        return new()
        {
            Id = id, PartNumber = "X-92", Name = name, Role = PartRole.Reference, Stock = "drawn-only",
            Length = size.Along(by[0]), Width = size.Along(by[1]), Thickness = size.Along(by[2]), Min = min,
            Orientation = new(On(Axis.X), On(Axis.Y), On(Axis.Z)), Appearance = look, Assemble = AssembleStyle.Drop, Step = null,
        };
    }
}
