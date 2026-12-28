using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Units;
using static Plans.Core.Engine.Pictures;
using G = Plans.Core.Plans.PowerWall.PowerWallGeometry;
using Gear = Plans.Core.Plans.PowerWall.PowerWallGear;

namespace Plans.Core.Plans.PowerWall;

/// <summary>
/// The rack's build (PW-D56): one job a step, with the words a builder reads and what each step's picture
/// shows, at every size. The box is built lying on its backer, stands up for its shelves and lies on its face for the
/// screws and cleats, always over the edge that stays on the floor.
/// </summary>
internal static class PowerWallPictureSteps
{
    public const string Glue = "wood-glue", LongScrew = "wood-screw-1-5-8in", ShortScrew = "wood-screw-1-1-4in", WallScrew = "exterior-screw-3-1-2in";

    private const string BoringDrill = "drill-boring", CuttingJigsaw = "jigsaw", TableSaw = "table-saw-bevel", Arrow = "arrow-down";

    /// <summary>The tools only the pictures show.</summary>
    public static IReadOnlyList<string> ToolIds { get; } = [BoringDrill, CuttingJigsaw, TableSaw, Arrow];

    /// <summary>In the order the hardware list shows them.</summary>
    private static readonly HardwareItem[] Items =
    [
        new(Glue, "Wood glue", 1, HardwareUnit.Each),
        new(LongScrew, "#8 x 1 5/8 in flat-head wood screws", 0, HardwareUnit.Each),
        new(ShortScrew, "#8 x 1 1/4 in flat-head wood screws", 0, HardwareUnit.Each),
        new(WallScrew, "#10 x 3 1/2 in exterior wood screws", 0, HardwareUnit.Each),
    ];

    private const string Prepare = "Before you cut", Cutting = "Cut", Making = "Parts", Box = "Box", Cleats = "Cleats", Hang = "Hang it";

    private const string DrawLines = "Draw these lines in pencil", CutLines = "Cut on these lines", ScrewsHere = "Screws go here";

    /// <summary>How far in the middle of a slot's round end is, and what the hole saw cuts.</summary>
    private const decimal HoleIn = G.SlotDepth - G.SlotWidth / 2, CordHole = 2.25m;

    /// <summary>How far out from the wall things lie while they are worked on.</summary>
    private const decimal Out = 16.5m;

    private static readonly Vec3 Straight = new(0, 0, 1), FromAbove = new(0, 13, 0), FromFront = new(0, 0, 11), FromTheRoom = new(0, 0, 16);

    public static (List<AssemblyStep> Steps, List<Part> Parts, List<HardwareItem> Hardware) Build(
        G g, ReferenceValues reference, IReadOnlyList<Part> parts)
    {
        const decimal floor = G.BottomHeight;
        var (t, w, iw, d, h, dep) = (g.T, g.Width, g.InnerWidth, g.Depth, g.Height, g.ShelfDepth);
        var letters = PowerWallV2.Letters;
        var centres = g.SlotCentres;
        var half = g.Slots / 2;   // the slot being worked on; the ones before it are done
        var sheets = SheetLayouter.Build(g.Plywood, parts.Where(p => p.Role == PartRole.Cut && p.Stock == g.Plywood.Id), crosscutFirst: true);
        var across = sheets.CutFirst == SheetCutDirection.Across;

        // ---- which parts ----
        List<string> Ids(Func<Part, bool> which) => [.. parts.Where(which).Select(p => p.Id)];
        static Func<Part, bool> Is(params string[] ids) => p => ids.Contains(p.Id);
        static bool Side(Part p) => p.Id.StartsWith("side-", StringComparison.Ordinal);
        static bool OfTheRack(Part p) => p.Role == PartRole.Cut && p.Id != "wall-cleat";
        static bool ToHang(Part p) => p.PartNumber[..2] is "TL" or "BC";
        static bool ToCharge(Part p) => p.PartNumber[..2] is "CH" or "BP" or "PS";

        // ---- the words' values ----
        static string Cut(decimal inches) => InchFormatter.Format(inches);
        static int Per(decimal length) => Math.Max(2, (int)Math.Ceiling(length / 6) + 1);
        var (back, bottom, shelf, run) = (Per(h), Per(dep), Per(g.ChargerShelfLength), Per(iw));
        var (backMark, topMark, cordUp) = (g.ChargerShelfBackBottom - floor, g.TopShelfUnderside - floor, g.CordHoleCentre - floor);
        var frontMark = backMark - g.ShelfRise;
        decimal[] rows = [t / 2, backMark + t / 2, topMark + t / 2];
        var first = g.Studs[0];
        var oneStud = g.Studs.Count == 1;
        var chargers = g.Chargers == 1 ? "charger" : $"{g.Chargers} chargers";
        var toTheLip = $"Set the {chargers}{(g.SparePacks > 0 ? " and your spare packs" : "")} against the lip";

        // ---- the rack as one piece, turned over an edge that stays on the floor ----
        var stand = new Vec3(0, -floor, h + 4);
        var onItsBack = Room(-1, w + 1, 0, d, stand.Z + t - h, stand.Z + t);
        PictureTurn onBack = new(Axis.X, new(0, floor, t), -90), onFace = new(Axis.X, new(0, floor, t + d), 90);
        PictureMove Posed(IReadOnlyList<string> ids, PictureTurn? turn, Vec3? from = null) => new(ids, stand, turn) { From = from };
        // A point of the rack while it lies on its face.
        Vec3 OnFace(decimal x, decimal up, decimal z) => new(x, t + d - z, up + t + d + stand.Z);

        // ---- the steps in order ----
        List<StepDef> defs =
        [
            new(Prepare, "Check your tools", "Every tool drops into a 1 1/2\" slot and hangs by its head or its battery foot. "
                + (g.Jigsaw ? "The jigsaw hangs by its battery in a 2 1/2\" slot. " : "") + "Measure yours.")
            {
                Key = "check-tools", Picture = OneDrill(),
                Lines =
                [
                    "Handle, 1 1/4\" wide or less", "Battery foot, 2 1/2\" wide or more",
                    .. g.Jigsaw ? ["Jigsaw, 2 3/8\" wide or less right under its battery"] : Array.Empty<string>(),
                ],
                Check = $"Is a tool wider than {Cut(g.Pitch)}? Give each tool more space on the plan before you cut.",
            },
            new(Prepare, "Find the studs", oneStud
                ? $"Find the stud where the rack will hang and mark its center. The rack hangs centered on it, so the stud is {Cut(first)} in from the rack's left end."
                : $"Find each stud where the rack will hang and mark its center. The plan expects {g.Studs.Count} studs, {Cut(g.Studs[1] - first)} center to center, the first one {Cut(first)} in from the rack's left end.")
            {
                Key = "find-studs", Picture = StudsBehind(),
                Check = oneStud ? null : "Different studs? Change the stud spacing or the first stud on the plan before you cut.",
                Tip = "Leave about 13\" of clear wall below the rack for the hanging tools.",
            },
            new(Cutting, sheets.Sheets.Count == 1 ? "Cut the sheet" : "Cut the sheets", across
                ? "Lay the plywood over a few 2x4s, good face down, and cut it across into these strips. Measure each from the fresh edge."
                : "Lay the plywood over a few 2x4s, good face down, and rip it along its 8 ft length into these strips. Follow the sheet layout in the cut list.")
            {
                Key = "cut-sheet", Picture = Strips(), WorksOn = p => p.Stock == g.Plywood.Id,
                Lines = sheets.Sheets.Count == 1
                    ? [.. sheets.Sheets[0].Strips.Select(s => Cut(s.Width))]
                    : [.. sheets.Sheets.Select((sheet, i) => $"Sheet {i + 1}: " + string.Join("; ", sheet.Strips.Select(s => Cut(s.Width))))],
                Check = "Each strip measures the same at both ends.",
                Caution = "Support both sides of the cut and run the saw against a clamped straight board.",
                Tip = "Many stores will make these cuts for you if you bring the layout.",
            },
            new(Cutting, "Cut the strips to length",
                "Cut each strip to the lengths on the cut list, and pencil each part's letter on it. Leave the 6 1/2\" strip (G) in one piece for the next step.")
            {
                Key = "cut-length", Picture = Pieces(), WorksOn = p => p.Stock == g.Plywood.Id,
                Check = "The sides (D, E) match exactly when you hold them together.",
            },
            new(Cutting, "Rip the cleats",
                "Tilt the saw blade 45 degrees, away from the fence, and rip the 6 1/2\" strip (G) down its length, so the wide face of each half is 3 1/2\". Each half is a cleat with one sloped edge.")
            {
                Key = "rip-cleats", Picture = Ripped(), WorksOn = Is("unit-cleat", "wall-cleat"),
                Check = "Set the two sloped edges back together. They should close up into a flat strip.",
                Caution = "Use the fence, a push stick and the saw's guard, which is off here only to show the cut. Keep your hands clear of the blade line.",
            },
            new(Making, "Mark the slots",
                "On the bottom (A), square a line in from the front edge for each slot, measured from the left end. Cross each line 3 1/4\" in from the front edge.")
            {
                Key = "mark-slots", Picture = SlotLines(), WorksOn = Is("bottom"),
                Lines = [.. centres.Select(Cut)],
            },
            new(Making, "Drill the slot holes",
                "Clamp scrap under the bottom (A) and drill a 1 1/2\" hole on each cross. The scrap stops the back face splintering.")
            {
                Key = "drill-slots", Picture = Drilling(), WorksOn = Is("bottom"),
                Check = $"The holes are {Cut(g.Pitch)} apart, center to center, and each one's far edge is 4\" in from the front edge.",
            },
            new(Making, "Cut the slots open",
                "On the bottom (A), draw a line from each side of every hole square to the front edge. Cut both lines with a jigsaw and the piece between them drops out."
                + (g.Jigsaw ? " The right-hand slot holds the jigsaw, so draw its lines 2 1/2\" apart, centered on the hole, and curve them in to meet its far edge." : ""))
            {
                Key = "open-slots", Picture = Sawing(), WorksOn = Is("bottom"),
                Check = "Slide a tool's handle into each slot. It should go in and out without rubbing.",
            },
            new(Making, "Mark the sides",
                "Lay the sides (D, E) inside face up with their back edges together, and mark both the same, up from the bottom end. Join the two charger shelf marks with a straight line.")
            {
                Key = "mark-sides", Picture = SideLines(), WorksOn = Side,
                Lines =
                [
                    $"Charger shelf, {Cut(backMark)} up, 3/4\" in from the back edge", $"Charger shelf, {Cut(frontMark)} up, at the front edge",
                    $"Top shelf, {Cut(topMark)} up, straight across",
                ],
                Check = "Hold the sides face to face. The lines should match.",
            },
            new(Making, "Mark the cord hole",
                $"On the left side (D), measure {Cut(cordUp)} up from the bottom end and 2 1/4\" in from the back edge. Draw a cross there for the hole the charger cords go through.")
            {
                Key = "mark-cord-hole", Picture = CordCross(), WorksOn = Is("side-left"),
            },
            new(Making, "Drill the cord hole",
                "Clamp scrap under the left side (D) and drill a 1 1/2\" hole on the cross. The scrap stops the back face splintering.")
            {
                Key = "cord-hole", Picture = CordHoleDrilled(), WorksOn = Is("side-left"),
            },
            new(Making, "Add the lip to its shelf",
                $"Glue the lip (J) on edge along the front of the charger shelf (F), its face flush with the shelf's front edge. Drive {run} of the 1 5/8\" screws up through the shelf into it.")
            {
                Key = "add-lip", Picture = LipOnShelf(), WorksOn = Is("charger-shelf", "lip"), Uses = [Glue], Hardware = [(LongScrew, run)],
                Tip = "Do this first. Once the shelf is in the box, a drill won't fit under it.",
            },
            new(Box, "Lay out the box",
                "Lay the backer (C) flat, good face up, and run glue along its two side edges. Stand the sides (D, E) against them with the lines facing in and the bottom ends flush, and clamp across.")
            {
                Key = "box-layout", Adds = p => p.Id == "backer" || Side(p), Uses = [Glue],
                Picture = new()
                {
                    Free = true, View = Look(0.55, 0.55), Focus = onItsBack,
                    Moves = [Posed(["backer"], onBack), Posed(["side-left"], onBack, new(-9, 0, 0)), Posed(["side-right"], onBack, new(9, 0, 0))],
                },
                Tip = "Their screws go in later, when the rack is face down and a drill can reach.",
            },
            new(Box, "Fit the bottom",
                $"Glue the bottom (A) between the sides, flush with their bottom ends, its back edge on the backer and its slots up. Drive {bottom} of the 1 5/8\" screws through each side into it.")
            {
                Key = "fit-bottom", Adds = Is("bottom"), Uses = [Glue], Hardware = [(LongScrew, 2 * bottom)],
                Picture = new() { Free = true, View = Look(0.55, 0.55), Focus = onItsBack, From = FromAbove, Moves = [Posed(["backer", "side-left", "side-right", "bottom"], onBack)] },
                Check = "Hold a framing square in the corner. The parts should meet square.",
            },
            new(Box, "Fit the charger shelf",
                $"Leave the clamps on and tip the box up onto its bottom end. Glue the charger shelf (F) between the sides, its underside on the sloped lines, its lip up and its back edge against the backer. Drive {shelf} of the 1 5/8\" screws through each side into it.")
            {
                Key = "fit-shelf", Adds = Is("charger-shelf", "lip"), Uses = [Glue], Hardware = [(LongScrew, 2 * shelf)],
                Picture = Standing("backer", "side-left", "side-right", "bottom", "charger-shelf", "lip"),
                Check = "The shelf drops toward the front of the rack, the same on both sides.",
            },
            new(Box, "Fit the top shelf",
                $"Glue the top shelf (B) between the sides with its underside on the top line and its back edge against the backer. Drive {bottom} of the 1 5/8\" screws through each side into it.")
            {
                Key = "fit-top", Adds = Is("top-shelf"), Uses = [Glue], Hardware = [(LongScrew, 2 * bottom)],
                Picture = Standing("backer", "side-left", "side-right", "bottom", "charger-shelf", "lip", "top-shelf"),
            },
            new(Box, "Screw on the backer",
                $"Turn the rack face down and drive {back} of the 1 5/8\" screws through each side into the backer (C). Then drive {run} through the backer into the bottom and into each shelf, on these rows up from the rack's bottom.")
            {
                Key = "screw-backer", Picture = BackerRows(), WorksOn = Is("backer"), Hardware = [(LongScrew, 2 * back + 3 * run)],
                Lines = [.. rows.Select(Cut)],
                Check = "Measure both diagonals before you drive the first screw. They should match within 1/8\".",
            },
            new(Cleats, "Fix the rack cleat",
                $"Glue one cleat (G) across the backer, its top 1/2\" below the top of the sides. Keep its wide face up and its sloped edge toward the bottom. Drive {run} of the 1 1/4\" screws through it into the backer.")
            {
                Key = "rack-cleat", Adds = Is("unit-cleat"), Uses = [Glue], Hardware = [(ShortScrew, run)],
                Picture = OnItsFace(0.55, "spacer") with
                {
                    From = FromAbove, Focus = Lying(d, right: 3), Marks = [new(OnFace(w + 1, h - 0.5m, 0), OnFace(w + 1, h, 0), "1/2\"")],
                },
                Lines = [$"{Cut(g.CleatLeft)} in from each end of the rack"],
                Tip = "Longer screws would poke through inside the rack.",
            },
            new(Cleats, "Add the bottom spacer",
                $"Glue the spacer (H) across the backer, flush with the bottom of the sides. Drive {run} of the 1 1/4\" screws through it into the backer.")
            {
                Key = "add-spacer", Adds = Is("spacer"), Uses = [Glue], Hardware = [(ShortScrew, run)], Picture = OnItsFace(0.6) with { From = FromAbove },
                Lines = [$"{Cut(g.CleatLeft)} in from each end of the rack"],
                Tip = "It keeps the rack from leaning back into the wall.",
            },
            new(Hang, "Anchor the wall cleat", oneStud
                ? "Hold the other cleat (G) level across the stud, sloped edge up and wide face out. Drive two 3 1/2\" screws into the stud, near the top and near the bottom."
                : "Hold the other cleat (G) level across the studs, sloped edge up and wide face out. Drive two 3 1/2\" screws into each stud, one near the top and one near the bottom.")
            {
                Key = "wall-cleat", Adds = Is("wall-cleat"), Hardware = [(WallScrew, 2 * g.Studs.Count)], Anchor = true, Picture = CleatOnWall(),
                Lines = [$"Bottom edge {Cut(g.WallCleatBottom)} up from the floor", $"Left end {Cut(first - g.CleatLeft)} left of the {(oneStud ? "" : "first ")}stud's center"],
                Check = "Every screw bites a stud.",
                Caution = oneStud
                    ? "One stud carries this rack, so add solid blocking between the studs if you can. Drywall anchors will not hold it."
                    : "Find the studs first. Drywall anchors alone will not hold a loaded rack.",
            },
            new(Hang, "Hang the rack",
                $"With a helper, lift the rack above the wall cleat and lower it until the two slopes lock together. Its bottom ends up {Cut(floor)} off the floor.")
            {
                Key = "hang-rack", People = 2, WorksOn = Is("unit-cleat", "wall-cleat"), Picture = Lowering(),
                Check = "The spacer (H) sits flat on the wall, and the rack won't lift off without going up first.",
            },
            new(Hang, g.Chargers == 1 ? "Set up the charger" : "Set up the chargers", Gear.HasStrip(g)
                ? $"Fix a power strip to the backer behind the charger shelf and run its cord out through the hole in the left side. {toTheLip}."
                : $"{toTheLip} and run the {(g.Chargers == 1 ? "cord" : "cords")} out through the hole in the left side.")
            {
                Key = "chargers", Adds = ToCharge,
                Picture = new()
                {
                    Free = true, View = Look(0.5, 0.26), From = FromTheRoom, Focus = Room(0, w, floor, g.Top, 0, t + d),
                    // The strip goes on the backer first, then each charger with its pack.
                    Moves =
                    [
                        .. Ids(p => p.PartNumber == "PS-01") is { Count: > 0 } strip ? [new PictureMove(strip, default)] : Array.Empty<PictureMove>(),
                        .. Enumerable.Range(0, g.Chargers).Select(i => new PictureMove([$"charger-{i}", $"charger-pack-{i}"], default) { From = new(0, 7, 17) }),
                        .. Enumerable.Range(0, g.SparePacks).Select(i => new PictureMove([$"spare-pack-{i}"], default) { From = new(0, 7, 17) }),
                    ],
                },
            },
            new(Hang, "Load the tools", "Slide each tool in from the front. Drills and impact drivers sit on their heads with the chuck to the wall"
                + (g.Slots > 2 ? "; multi-tools and grinders hang nose down by the battery foot." : ".")
                + (g.Jigsaw ? " The jigsaw hangs by its battery in the right-hand slot, blade to the wall." : ""))
            {
                Key = "load-tools", Adds = ToHang,
                Picture = new()
                {
                    Free = true, View = Look(0.55, 0.22), From = FromTheRoom,
                    // The jigsaw comes in with its blade on.
                    Moves =
                    [
                        .. Ids(p => p.PartNumber == "BC-01") is { Count: > 0 } cases ? [new PictureMove(cases, default) { From = new(0, 8, 4) }] : Array.Empty<PictureMove>(),
                        .. Ids(p => p.PartNumber is "TL-04" or "TL-06") is { Count: > 1 } jigsaw ? [new PictureMove(jigsaw, default) { From = FromTheRoom }] : Array.Empty<PictureMove>(),
                    ],
                },
                Caution = "Lock each trigger before you slide a tool in.",
            },
        ];
        return StepListBuilder.Build(parts, defs, Items);

        // ---- the rack at work ----

        // The room the box takes lying down, on its face or its back.
        PlanExtent Lying(decimal high, decimal right = 0) => Room(-1, w + 1 + right, 0, high, stand.Z + t + d, stand.Z + t + d + h);

        StepPicture Standing(params string[] ids) => new()
        {
            Free = true, View = Look(0.5, 0.3), From = FromFront, Focus = Room(-1, w + 1, 0, h, stand.Z + t, stand.Z + t + d), Moves = [Posed(ids, null)],
        };

        // A picture draws whatever it moves, so a part that goes on later is not named.
        StepPicture OnItsFace(double up, params string[] later) => new()
        {
            View = Look(0.45, up), Focus = Lying(t + d), Moves = [Posed(Ids(p => OfTheRack(p) && !later.Contains(p.Id)), onFace)],
        };

        // Three rows of screws, each measured from the rack's bottom end on a line of its own.
        StepPicture BackerRows()
        {
            var marks = rows.SelectMany(up => Enumerable.Range(0, run).SelectMany(k =>
            {
                var x = t + 2 + k * (iw - 4) / (run - 1);
                return new[] { Pencil(OnFace(x - 0.6m, up, t - 0.05m), OnFace(x + 0.6m, up, t - 0.05m)), Pencil(OnFace(x, up - 0.6m, t - 0.05m), OnFace(x, up + 0.6m, t - 0.05m)) };
            })).ToList();
            marks.AddRange(rows.Select((up, k) => new PictureMark(OnFace(w + 2 + k * 4, 0, t), OnFace(w + 2 + k * 4, up, t), Cut(up))));
            marks.Add(Pencil(OnFace(w / 2, -2.5m, t), OnFace(w / 2, -2.5m, t), "Rack's bottom end"));
            return OnItsFace(0.6, "unit-cleat", "spacer") with { Focus = Lying(t + d, right: 10), Marks = marks, Key = ScrewsHere };
        }

        IEnumerable<Part> WallStuds() => g.Studs.Select((x, i) => Prop($"stud-{i + 1}", "Stud", new(x - 0.75m, 27, -4.15m), new(1.5m, 62, 3.5m), Appearance.Wall));

        StepPicture CleatOnWall()
        {
            var (y, z) = (g.WallCleatBottom, t + 0.1m);
            return new()
            {
                View = Look(0.35, 0.16), From = new(0, 0, 14), Hides = Ids(OfTheRack), Props = [.. WallStuds()], Key = ScrewsHere,
                Focus = Room(-5, w + 3, y - 13, y + 9, -3, 1),
                Marks =
                [
                    .. g.Studs.SelectMany(x => new[] { 0.9m, 2.8m }.SelectMany(up => new[]
                    {
                        Pencil(new(x - 0.35m, y + up, z), new(x + 0.35m, y + up, z)), Pencil(new(x, y + up - 0.35m, z), new(x, y + up + 0.35m, z)),
                    })),
                    Pencil(new(w * 0.4m, y, z), new(w * 0.4m, y - 9, z), $"{Cut(y)} up from the floor") with { Dashed = true },
                    new(new(g.CleatLeft, y + 6, z), new(first, y + 6, z), Cut(first - g.CleatLeft)),
                ],
            };
        }

        // From the side, close to the two slopes.
        StepPicture Lowering() => new()
        {
            View = Look(-1.2, 0.1), Focus = Room(-0.5m, 3, g.WallCleatBottom - 1.5m, g.Top + 4.5m, -1, 6),
            Moves = [new(Ids(OfTheRack), new(0, 3.5m, 0)) { From = new(0, 0, 40) }],
            Props =
            [
                .. WallStuds(),
                ToolPart.Place(reference, Arrow, new(-0.65m, g.RackCleatBottom, t + d / 2), "arrow", "X-92", "The way it goes", AssembleStyle.Drop, step: 0) with { Stock = Drawn },
            ],
        };

        // ---- the parts being made ----

        StepPicture OneDrill()
        {
            var drill = reference.Tools["drill"];
            var (x, y, z) = (w / 2, 0m, Out);
            return new()
            {
                View = Look(0.32, 0.12), Focus = Room(x - 7, x + 7, -1.6m, 9, z, z + drill.Footprint.Depth),
                Props = [Placed("drill", new(x - drill.Footprint.Width / 2, y, z), "one-drill", ToolFacing.NegativeZ)],
                Marks =
                [
                    new(new(x - 0.625m, 3.4m, z + 6.8m), new(x + 0.625m, 3.4m, z + 6.8m), $"{Cut(1.25m)} or less"),
                    new(new(x + 1.25m, -0.6m, z + 7.7m), new(x - 1.25m, -0.6m, z + 7.7m), $"{Cut(2.5m)} or more"),
                ],
            };
        }

        StepPicture StudsBehind()
        {
            var (top, z) = (g.Top, 0.2m);
            PictureMark Edge(decimal x0, decimal y0, decimal x1, decimal y1) => Pencil(new(x0, y0, z), new(x1, y1, z)) with { Dashed = true };
            return new()
            {
                View = Straight, Focus = Room(-5, w + 5, floor - 14, top + 12, -1, 0), Props = [.. WallStuds()], Key = "Mark the middle of each stud",
                Marks =
                [
                    Edge(0, floor, w, floor), Edge(0, top, w, top), Edge(0, floor, 0, top), Edge(w, floor, w, top),
                    Pencil(new(w / 2, floor + h / 2, z), new(w / 2, floor + h / 2, z), "Your rack goes here"),
                    .. g.Studs.Select(x => Pencil(new(x, floor - 5, z), new(x, top + 6, z))),
                    new(new(0, top + 5, z), new(first, top + 5, z), Cut(first)),
                    .. oneStud ? [] : new[] { new PictureMark(new(g.Studs[1], floor - 4, z), new(first, floor - 4, z), Cut(g.Studs[1] - first)) },
                ],
            };
        }

        // The whole sheet from above, its cuts in orange.
        StepPicture Strips()
        {
            var (props, marks) = (new List<Part>(), new List<PictureMark>());
            var (length, span) = across ? (sheets.Width, sheets.Length) : (sheets.Length, sheets.Width);
            foreach (var (sheet, k) in sheets.Sheets.Select((sheet, k) => (sheet, k)))
            {
                var (top, from) = (-k * 62m, 0m);
                Part Strip(string id, string name, decimal at, decimal wide) => across
                    ? Prop(id, name, new(at, top - length, 0), new(wide, length, t), Appearance.Sheet)
                    : Prop(id, name, new(0, top - at - wide, 0), new(length, wide, t), Appearance.Sheet);
                foreach (var (strip, i) in sheet.Strips.Select((strip, i) => (strip, i)))
                {
                    var end = from + strip.Width;
                    props.Add(Strip($"strip-{k + 1}-{i + 1}", "Strip", from, strip.Width));
                    if (end < span - 0.5m)
                        marks.Add(across ? Pencil(new(end + 0.06m, top + 1.5m, 1), new(end + 0.06m, top - length - 1.5m, 1)) : Pencil(new(-1.5m, top - end - 0.06m, 1), new(length + 1.5m, top - end - 0.06m, 1)));
                    marks.Add(across
                        ? new(new(from, top + (i % 2 == 0 ? 3 : 8), 1), new(end, top + (i % 2 == 0 ? 3 : 8), 1), Cut(strip.Width))
                        : new(new(-3, top - end, 1), new(-3, top - from, 1), Cut(strip.Width)));
                    from = end + BoardLayouter.Kerf;
                }

                if (span - from > 1)
                {
                    props.Add(Strip($"strip-{k + 1}-rest", "Left over", from, span - from));
                    if (span - from > 8)
                        marks.Add(across ? Words((from + span) / 2, top - length / 2, "Left over") : Words(length / 2, top - (from + span) / 2, "Left over"));
                }
            }

            return new()
            {
                View = Straight, Props = props, Marks = marks, Key = CutLines,
                Focus = Room(across ? -1 : -8, 97, 60 - 62 * sheets.Sheets.Count - sheets.Width, 10, -1, 1),
            };
        }

        // The strips pulled apart and cut to length, each piece with its letter.
        StepPicture Pieces()
        {
            var props = new List<Part>();
            var right = 0m;
            foreach (var (sheet, k) in sheets.Sheets.Select((sheet, k) => (sheet, k)))
            {
                var (top, from) = (-k * 74m, 0m);
                foreach (var (strip, i) in sheet.Strips.Select((strip, i) => (strip, i)))
                {
                    var along = 0m;
                    foreach (var (piece, n) in strip.Parts.Select((piece, n) => (piece, n)))
                    {
                        props.Add(Prop($"piece-{k + 1}-{i + 1}-{n + 1}", "Part", across ? new(from, top - along - piece.Length, 0) : new(along, top - from - piece.Width, 0),
                            across ? new(piece.Width, piece.Length, t) : new(piece.Length, piece.Width, t), Appearance.Sheet) with { Letter = letters[piece.PartNumber] });
                        along += piece.Length + 3;
                    }

                    right = Math.Max(right, across ? from + strip.Width : along - 3);
                    from += strip.Width + 4;
                }
            }

            return new()
            {
                View = Straight, Props = props,
                Focus = Room(-1, right + 1, props.Min(p => p.Min.Y) - 1, 1, -1, 1),
            };
        }

        // The end of the cut: the two halves on the saw, the tilted blade between them.
        StepPicture Ripped()
        {
            var saw = reference.Tools[TableSaw];
            var table = saw.Points["table"];
            var (x, z, high) = (w / 2, g.CleatLength + 4, table.Y);
            var fall = Slope.FromRiseRun(1m, 1m);
            Part Half(string id, decimal left, SlotEdge edge, LongFace wide) => new()
            {
                Id = id, PartNumber = "X-92", Name = "Cleat", Role = PartRole.Reference, Stock = Drawn,
                Letter = id == "rip-left" ? letters["CL-01"] : null,
                Length = g.CleatLength, Width = G.CleatWidth, Thickness = t, Min = new(left, high, z + 0.5m - g.CleatLength),
                Orientation = new(PartDimension.Width, PartDimension.Thickness, PartDimension.Length), Cuts = [new Bevel(edge, fall, wide)],
                Appearance = Appearance.Sheet, Assemble = AssembleStyle.Drop, Step = null,
            };
            var up = high + t + 0.1m;
            return new()
            {
                View = Look(-0.42, 0.5), Focus = Room(x - 12.5m, x + 10, 6, 15.5m, z - 6, z + 10),
                Props =
                [
                    Half("rip-right", x - 0.3m, SlotEdge.UMin, LongFace.Front), Half("rip-left", x - 3.2m, SlotEdge.UMax, LongFace.Back),
                    Placed(TableSaw, new(x + 0.375m - table.X, 0, z - table.Z), "rip-saw"),
                ],
                Marks =
                [
                    new(new(x - 0.3m, up, z - 0.5m), new(x + 3.2m, up, z - 0.5m), Cut(3.5m)),
                    Pencil(new(x - 3.6m, up, z + 3), new(x - 3.6m, up, z + 3), "45°"),
                ],
            };
        }

        // The bottom flat on the page, front edge down.
        StepPicture SlotLines()
        {
            var z = t + 0.3m;
            var every = g.Slots > 8 ? 2 : 1;
            var cross = -dep + HoleIn;
            return new()
            {
                View = Straight, Focus = Room(-6, iw + 1, -dep - 4, 2.5m, -1, 1), Key = DrawLines,
                Props =
                [
                    Prop("bottom-blank", "Slotted bottom", new(0, -dep, 0), new(iw, dep, t), Appearance.Sheet) with { Letter = letters["BT-01"] },
                ],
                Marks =
                [
                    .. centres.SelectMany(x => new[] { Pencil(new(x, -dep, z), new(x, cross + 1.4m, z)), Pencil(new(x - 0.7m, cross, z), new(x + 0.7m, cross, z)) }),
                    .. centres.Where((_, i) => i % every == 0).Select(x => Words(x, -dep - 1.6m, Cut(x))),
                    new(new(-1.4m, -dep, z), new(-1.4m, cross, z), Cut(HoleIn)),
                    Words(iw / 2, 1.2m, "Back edge"), Words(2.4m, -1.3m, "Left end"),
                ],
            };
        }

        // The bottom lying flat, its front edge toward you; its first slots cut open, and from there to `drilled` a hole.
        Part FlatBottom(string id, decimal under, int open, int drilled)
        {
            return PowerWallGenerator.Make(id, "X-92", "Slotted bottom", PartRole.Reference, Drawn,
                new(t, under, Out), new(iw, t, dep), PowerWallGenerator.Flat, step: null, explode: null, Appearance.Sheet) with
            {
                Letter = letters["BT-01"],
                Cuts =
                [
                    .. centres.Take(open).Select((x, i) => new Slot(SlotEdge.VMax, x, g.WidthOfSlot(i), G.SlotDepth)),
                    .. centres.Skip(open).Take(drilled - open).Select(x => new Hole(x, dep - HoleIn, G.SlotWidth)),
                ],
            };
        }

        Part Placed(string tool, Vec3 min, string id, ToolFacing facing = ToolFacing.PositiveZ) =>
            ToolPart.Place(reference, tool, min, id, "X-92", reference.Tools[tool].Name, AssembleStyle.Drop, step: 0, facing) with { Stock = Drawn };

        // A round steel piece standing upright.
        Part Steel(string id, Vec3 foot, decimal wide, decimal high) => new()
        {
            Id = id, PartNumber = "X-92", Name = "Hole saw", Role = PartRole.Reference, Stock = Drawn, Length = high, Width = wide, Thickness = wide,
            Min = new(foot.X - wide / 2, foot.Y, foot.Z - wide / 2), Orientation = new(PartDimension.Width, PartDimension.Length, PartDimension.Thickness),
            Shape = PartShape.Cylinder, Appearance = Appearance.Metal, Assemble = AssembleStyle.Drop, Step = null,
        };

        // A drill with its hole saw, lifted clear of the hole it has just cut.
        IEnumerable<Part> HoleSawOver(Vec3 hole, string id)
        {
            var teeth = hole with { Y = hole.Y + 1.9m };
            return
            [
                Placed(BoringDrill, Gear.From(teeth with { Y = teeth.Y + 2.25m }, reference.Tools[BoringDrill].Points["chuck"]), id + "boring-drill"),
                Steel(id + "hole-saw", teeth, 1.48m, 0.5m), Steel(id + "hole-saw-shank", teeth with { Y = teeth.Y + 0.5m }, 0.4m, 1.85m),
            ];
        }

        StepPicture Drilling()
        {
            var (y, z) = (0.75m + t, Out + dep - HoleIn);
            var at = new Vec3(t + centres[half], y, z);
            var (one, two) = (Math.Max(0, half - 2), Math.Max(1, half - 1));
            return new()
            {
                View = Look(0.22, 0.8), Key = half < g.Slots - 1 ? "Drill on each of these crosses" : null,
                Focus = Room(Math.Max(-3, at.X - 17), Math.Min(w + 3, at.X + 17), 0, 13, Out - 1, Out + dep + 1),
                Props =
                [
                    Prop("scrap", "Scrap", new(t - 2.5m, 0, Out - 1.5m), new(iw + 5, 0.75m, dep + 3), Appearance.Mdf),
                    FlatBottom("bottom-drilled", 0.75m, 0, half + 1), .. HoleSawOver(at, ""),
                ],
                Marks =
                [
                    .. centres.Skip(half + 1).SelectMany(x => new[]
                    {
                        Pencil(new(t + x, y + 0.05m, Out + dep), new(t + x, y + 0.05m, z - 1.4m)), Pencil(new(t + x - 0.7m, y + 0.05m, z), new(t + x + 0.7m, y + 0.05m, z)),
                    }),
                    new(new(t + centres[one], y + 0.05m, z - 1.8m), new(t + centres[two], y + 0.05m, z - 1.8m), Cut(centres[two] - centres[one])),
                ],
            };
        }

        StepPicture Sawing()
        {
            var (y, front) = (3.5m + t, Out + dep);
            var jigsaw = reference.Tools[CuttingJigsaw];
            var left = t + centres[half] - g.WidthOfSlot(half) / 2;
            var blade = new Vec3(left, y - 0.1m, front - 1.1m);
            var lines = new List<PictureMark>();
            foreach (var (x, i) in centres.Select((x, i) => (t + x, i)).Skip(half))
            {
                var (r, over) = (g.WidthOfSlot(i) / 2, y + 0.05m);
                var hole = front - G.SlotDepth + r;   // the middle of its round end
                lines.AddRange([Pencil(new(x - r, over, front), new(x - r, over, hole)), Pencil(new(x + r, over, front), new(x + r, over, hole))]);
                if (r == G.SlotWidth / 2)
                    continue;
                // The wider slot's own round end, meeting the hole at its far edge.
                var arc = Enumerable.Range(0, 13).Select(k => Math.PI * k / 12)
                    .Select(a => new Vec3(x - r * Math.Round((decimal)Math.Cos(a), 4), over, hole - r * Math.Round((decimal)Math.Sin(a), 4))).ToList();
                lines.AddRange(arc.Zip(arc.Skip(1), (a, b) => Pencil(a, b)));
            }

            return new()
            {
                View = Look(-0.5, 0.85), Key = CutLines, Marks = lines,
                Focus = Room(Math.Max(0, left - 30), Math.Min(w, left + 30), 0, 11, Out, front + 7),
                Props =
                [
                    Prop("rest-left", "2x4", new(t + 0.25m, 0, Out - 1.5m), new(1.5m, 3.5m, dep + 3), Appearance.Lumber),
                    Prop("rest-right", "2x4", new(t + iw - 1.75m, 0, Out - 1.5m), new(1.5m, 3.5m, dep + 3), Appearance.Lumber),
                    FlatBottom("bottom-opened", 3.5m, half, g.Slots),
                    Placed(CuttingJigsaw, Gear.From(blade, Gear.Facing(jigsaw, "blade", ToolFacing.NegativeZ)), "cutting-jigsaw", ToolFacing.NegativeZ),
                    Prop("cutting-blade", "Blade", new(blade.X - 0.03m, blade.Y - 1.7m, blade.Z - 0.16m), new(0.06m, 3.4m, 0.32m), Appearance.BrightMetal),
                ],
            };
        }

        // A side flat on the page, inside up; its back edge at x, its front away from the other side.
        Part FlatSide(string id, string number, decimal x, bool left) =>
            Prop(id, left ? "Side, left" : "Side, right", new(left ? x - d : x, 0, 0), new(d, h, t), Appearance.Sheet) with { Letter = letters[number] };

        StepPicture SideLines()
        {
            const decimal apart = 0.4m;
            var z = t + 0.3m;
            var (far, end) = (apart + d, apart + d + 1.2m);
            return new()
            {
                View = Straight, Key = DrawLines, Focus = Room(-end - 5, end + 5, -2.5m, h + 2.4m, -1, 1),
                Props = [FlatSide("side-left-blank", "SD-01", -apart, left: true), FlatSide("side-right-blank", "SD-02", apart, left: false)],
                Marks =
                [
                    .. new[] { -1, 1 }.SelectMany(s => new[]
                    {
                        Pencil(new(s * apart, topMark, z), new(s * far, topMark, z)), Pencil(new(s * (apart + t), backMark, z), new(s * far, frontMark, z)),
                    }),
                    new(new(-end, 0, z), new(-end, frontMark, z), Cut(frontMark)), new(new(end, topMark, z), new(end, 0, z), Cut(topMark)),
                    // Right under the mark it measures, drawn downward so its words stand clear of the line.
                    new(new(-apart - t, backMark, z), new(-apart - t, 0, z), Cut(backMark)),
                    Words(0, h + 1.2m, "Back edges together"), Words(0, -1.2m, "Bottom ends"),
                ],
            };
        }

        StepPicture CordCross()
        {
            var z = t + 0.3m;
            return new()
            {
                View = Straight, Key = "Draw this cross in pencil", Focus = Room(-d - 3, 5, -2, h + 3, -1, 1),
                Props = [FlatSide("side-left-marked", "SD-01", 0, left: true)],
                Marks =
                [
                    Pencil(new(-CordHole - 1.2m, cordUp, z), new(-CordHole + 1.2m, cordUp, z)), Pencil(new(-CordHole, cordUp - 1.2m, z), new(-CordHole, cordUp + 1.2m, z)),
                    new(new(1.4m, cordUp, z), new(1.4m, 0, z), Cut(cordUp)), new(new(-CordHole, h + 1.2m, z), new(0, h + 1.2m, z), Cut(CordHole)),
                    Words(-d / 2, -1.2m, "Bottom end"),
                ],
            };
        }

        // The left side on scrap, inside up: its bottom end to the left and its back edge toward the reader.
        StepPicture CordHoleDrilled()
        {
            var at = new Vec3(t + cordUp, 0.75m + t, Out + d - CordHole);
            return new()
            {
                View = Look(0.22, 0.8), Focus = Room(t - 1, t + h + 1, 0, 13, Out - 1, Out + d + 1),
                Props =
                [
                    Prop("cord-scrap", "Scrap", new(t - 2, 0, Out - 1.5m), new(h + 4, 0.75m, d + 3), Appearance.Mdf),
                    PowerWallGenerator.Make("side-left-drilled", "X-92", "Side, left", PartRole.Reference, Drawn,
                        new(t, 0.75m, Out), new(h, t, d), PowerWallGenerator.Flat, step: null, explode: null, Appearance.Sheet) with
                    {
                        Letter = letters["SD-01"], Cuts = [new Hole(cordUp, d - CordHole, G.SlotWidth)],
                    },
                    .. HoleSawOver(at, "cord-"),
                ],
            };
        }

        // The charger shelf flat on the floor, without its slope, and the lip dropping onto its front edge.
        StepPicture LipOnShelf()
        {
            var (yb, zb) = (g.ChargerShelfBackBottom, g.ChargerShelfBackZ);
            var level = new PictureTurn(Axis.X, new(0, yb, zb), -(decimal)(Math.Atan2((double)g.ShelfRise, (double)g.ShelfRun) * 180 / Math.PI));
            var shift = new Vec3(0, -yb, Out - zb);
            return new()
            {
                View = Look(0.5, 0.5), Focus = Room(t, t + iw, 0, 4, Out, Out + g.ChargerShelfLength),
                Moves = [new(["charger-shelf"], shift, level), new(["lip"], shift, level) { From = new(0, 8, 0) }],
            };
        }
    }
}
