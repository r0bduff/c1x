using Plans.Core.Engine;
using Plans.Core.Results;
using Plans.Core.Units;

namespace Plans.Core.Plans.ToteWall;

/// <summary>
/// The tote wall's build from version 2 (TW-D40): up to 18 steps, one job each, with the words a builder reads and what
/// each step's picture shows. Words follow the counts at every size: never "1 uprights", never "the first bay" of one.
/// </summary>
internal static class ToteWallPictureSteps
{
    // Camera directions, from the rack toward the eye.
    private static readonly Vec3 Whole = new(0.55m, 0.3m, 0.78m), Straight = new(0, 0, 1), Low = new(0.46m, 0.26m, 0.85m),
        Close = new(0.45m, 0.35m, 0.82m), OverFloor = new(0.36m, 0.66m, 0.66m), Front = new(0.29m, 0.12m, 0.95m),
        Behind = new(0.51m, 0.2m, -0.84m);

    // Where new parts come in from.
    private static readonly Vec3 Above = new(0, 26, 0), InFront = new(0, 0, 44), AtTheBack = new(0, 0, -40);

    /// <summary>How far apart the parts lie on the page while they are cut: rails and uprights side by side, stringers above.</summary>
    private const decimal RailSpace = 3m, UprightSpace = 5.25m, StringerSpace = 4.75m, PageGap = 4m;

    private const int RailsPerRow = 24;

    /// <summary>A pencil mark runs this far past the board, so it can be seen.</summary>
    private const decimal MarkRun = 3m;

    /// <param name="boardFeet">The shortest 2x4 every part can come from, in feet.</param>
    public static (List<AssemblyStep> Steps, List<Part> Parts) Build(
        ToteWallGeometry g, bool ripRails, IReadOnlyList<Part> parts, IReadOnlyDictionary<string, string> letters,
        IReadOnlyList<HardwareItem> hardware, decimal boardFeet)
    {
        static bool Is(Part p, string prefix, string? suffix = null) =>
            p.Id.StartsWith(prefix, StringComparison.Ordinal) && (suffix is null || p.Id.EndsWith(suffix, StringComparison.Ordinal));
        static bool FirstRail(Part p) => p.Id is "rail-b1-r1-L" or "rail-b1-r1-R";
        static bool FirstTote(Part p) => p.Id == "tote-b1-r1";
        static bool LaterRail(Part p) => Is(p, "rail-") && !FirstRail(p);
        static bool LaterTote(Part p) => Is(p, "tote-") && !FirstTote(p);

        string Letter(string id) => letters[parts.First(p => p.Id == id).PartNumber];
        string Cut(decimal inches) => InchFormatter.Format(inches);

        // ---- the words' values ----
        var (upright, rail, plain) = (Letter("upright-0-back"), Letter("rail-b1-r1-L"), Letter("stringer-top-back"));
        var bottom = Letter("stringer-bottom-back");
        var perFrame = g.Bays + 1;
        var (rails, totes) = (2 * g.Bays * g.Rows, g.Bays * g.Rows);
        var marks = g.RailTops.Select(top => top - g.Thickness).ToList();   // measured from the upright's bottom end
        var stringers = g.TreatedBottom
            ? $"2 stringers ({plain}) and 2 treated stringers ({bottom})"
            : $"4 stringers ({plain})";
        var firstRails =
            $"On each side of {(rails == 2 ? "the bay" : "the first bay")}, fit a rail ({rail}) {(ripRails ? "" : "on edge ")}inside the uprights, "
            + $"back to front, top on your {(g.Rows == 1 ? "mark" : "lowest mark")}. "
            + (ripRails
                ? "Screw it factory edge up, two 2 1/2\" screws into each upright; the tote lip rides on that edge."
                : "Drive two 2 1/2\" screws into each upright.");
        var tall = g.TopRailTop > ToteWallV1.ReachLimit;
        var tippy = g.FreeStanding && g.OverallHeight > ToteWallV1.MaxTipRatio * g.FrameDepth;
        var braces = new BraceWords(g, parts, letters);

        // ---- the steps in order ----
        List<StepDef> defs =
        [
            new("Cut", "Check your tote", g.Tote.Id == ToteWallGeometry.CustomToteId
                ? $"Measure one tote again before you cut: {Cut(g.Tote.RimWidth)} across the lip, lip {Cut(g.Tote.LipHeight)} up from the floor, {Cut(g.Tote.HeightWithLid)} tall with its lid. Every rail height comes from these numbers."
                : $"Measure one tote: {Cut(g.Tote.RimWidth)} across the lip, lip {Cut(g.Tote.LipHeight)} up from the floor. Same numbers? Carry on.")
            {
                Key = "check-tote", WorksOn = FirstTote, Picture = MeasuredTote(g, parts.First(FirstTote)),
                Check = g.Tote.Id == ToteWallGeometry.CustomToteId
                    ? "Different numbers? Fix them on the plan before you cut."
                    : "Different numbers? Switch to Custom tote on the plan before you cut.",
            },
            new("Cut", "Rip the rail stock",
                $"Rip each rail board in half lengthwise into strips {Cut(parts.First(FirstRail).Width)} wide, and keep track of the uncut factory edges.")
            {
                Key = "rip-rails", When = ripRails, WorksOn = p => Is(p, "rail-"), Picture = Page(p => Is(p, "rail-")),
                Caution = "Ripping: use the fence and a push stick, or a circular saw with a rip guide. Keep your hands clear of the blade line.",
            },
            new("Cut", "Cut the uprights",
                $"Clamp a scrap block to the saw's fence or a support at saw height, {Cut(g.UprightLength)} from the blade. Every upright ({upright}) cut against it comes out the same length, so the frames come out square.")
            {
                Key = "cut-uprights", WorksOn = p => Is(p, "upright-"),
                Picture = Page(p => Is(p, "upright-") || (ripRails && Is(p, "rail-"))),
            },
            new("Cut", "Cut stringers and rails",
                $"Cut {stringers} at {Cut(g.OverallWidth)}, then {rails} rails ({rail}) at {Cut(g.FrameDepth)} on a stop block. Move the stop block for each run of identical parts.")
            {
                Key = "cut-stringers-and-rails", WorksOn = p => Is(p, "stringer-") || Is(p, "rail-"),
                Picture = Page(p => p.Role == PartRole.Cut && !Is(p, "brace-")),
            },
            new("Cut", "Mark the rail heights", marks.Count switch
            {
                1 => $"On one upright ({upright}), mark the rail top {Cut(marks[0])} from its bottom end.",
                2 => $"On one upright ({upright}), mark each rail top measured from its bottom end: {Cut(marks[0])} and {Cut(marks[1])}.",
                _ => $"On one upright ({upright}), mark each rail top at the heights below, measured from its bottom end.",
            })
            {
                Key = "mark-rail-heights", WorksOn = p => p.Id == "upright-0-back",
                Lines = marks.Count > 2 ? [.. marks.Select(Cut)] : [],
                Check = "Every mark is measured from the bottom end, never the top.",
                Picture = SideBySide(p => p.Id == "upright-0-back"),
            },
            new("Cut", "Transfer the marks",
                $"Clamp all {2 * perFrame} uprights ({upright}) side by side, bottom ends against a straight board, and square "
                + (g.Rows == 1 ? "the mark across all of them. One mark keeps every rail level." : "each mark across all of them. One set of marks keeps every rail level."))
            { Key = "transfer-marks", WorksOn = p => Is(p, "upright-"), Picture = SideBySide(p => Is(p, "upright-")) },
            new("Frames", "Lay out the back frame", g.TreatedBottom
                ? $"Lay the treated stringer ({bottom}) and a plain stringer ({plain}) flat on the floor, inside edges {Cut(g.UprightLength)} apart, treated one at the bottom. The treated board is the one that sits on the floor."
                : $"Lay two stringers ({plain}) flat on the floor, inside edges {Cut(g.UprightLength)} apart. One is the frame's top and one its bottom.")
            { Key = "lay-out-back-frame", Adds = p => Is(p, "stringer-", "-back"), Picture = OnTheFloor(p => Is(p, "stringer-", "-back")) },
            new("Frames", "Screw in the back uprights", g.Bays == 1
                ? $"Set 2 uprights ({upright}) between the stringers, flush with their ends, {Cut(g.BayOpening)} of clear space between them. Drive two 3\" screws through each stringer into each end of both uprights."
                : $"Set {perFrame} uprights ({upright}) between the stringers, the end ones flush with the stringer ends, {Cut(g.BayOpening)} of clear space between each pair. A {Cut(g.BayOpening)} scrap makes a good spacer; drive two 3\" screws through each stringer into each end of every upright.")
            {
                Key = "screw-in-uprights", Adds = p => Is(p, "upright-", "-back"), Picture = OnTheFloor(p => Is(p, "", "-back")),
                Hardware = [(ToteWallGenerator.ThreeInchScrew, 4 * perFrame)],
                Check = "Measure both diagonals. They should match within 1/16\".",
            },
            new("Frames", "Build the front frame", "Build the front frame the same way, right on top of the back one, uprights lined up.")
            {
                Key = "build-front-frame", Adds = p => Is(p, "stringer-", "-front") || Is(p, "upright-", "-front"), Picture = OnTheFloor(_ => true),
                Hardware = [(ToteWallGenerator.ThreeInchScrew, 4 * perFrame)],
                Check = "Measure both diagonals. They should match within 1/16\".",
            },
            new("Rails", "Stand the frames",
                $"With a helper, stand both frames on their {(g.TreatedBottom ? "treated" : "bottom")} stringers, back and front, outside faces {Cut(g.FrameDepth)} apart. Your helper holds them while you fit the {(rails == 2 ? "rails" : "first rails")}.")
            { Key = "stand-frames", People = 2, Picture = new() { View = Whole } },
            new("Rails", rails == 2 ? "Fit the rails" : "Fit the first rails", firstRails)
            {
                Key = "fit-first-rails", Adds = FirstRail, Picture = FirstBay(),
                Hardware = [(ToteWallGenerator.TwoAndAHalfInchScrew, 8)],
            },
            new("Rails", totes == 1 ? "Test-fit the tote" : "Test-fit one tote", totes == 1
                ? "Slide the tote in on the rails to check the fit."
                : "Slide one tote in on the first rails before you go further.")
            {
                Key = "test-fit-tote", Adds = FirstTote, Picture = FirstBay(),
                Check = $"It should slide with about {Cut(g.RimToUpright)} of play each side. Tight? Check the rail height against your mark.",
            },
            new("Rails", "Fit the other rails",
                $"Fit the other {rails - 2} rails ({rail}) the same way, {(g.Rows == 1 ? "bay by bay" : "row by row from the bottom")}.")
            {
                Key = "fit-rest-of-rails", When = rails > 2, Adds = LaterRail, Picture = new() { View = Whole, From = InFront },
                Hardware = [(ToteWallGenerator.TwoAndAHalfInchScrew, 4 * (rails - 2))],
            },
            .. g.FreeStanding ? Braced() : [Anchored()],
            new("Totes", "Square and level",
                "Check the rack is level side to side and front to back. If it rocks, shim under the bottom stringers.")
            { Key = "square-and-level", WorksOn = p => Is(p, "stringer-bottom-"), Picture = new() { View = Whole } },
            new("Totes", totes == 2 ? "Load the other tote" : "Load the totes", (totes, g.Rows) switch
            {
                (2, 1) => "Slide in the other tote.",
                (2, _) => "Slide the other tote into the top row. Keep the heavier one at the bottom.",
                (_, 1) => $"Slide in the other {totes - 1} totes.",
                _ => $"Slide in the other {totes - 1} totes. Heavy ones go low.",
            })
            {
                Key = "load-totes", When = totes > 1, Adds = LaterTote, Picture = new() { View = Whole, From = InFront },
                Caution = (tall, tippy) switch
                {
                    (true, true) => "This rack is tall for its depth, and the top row is above easy reach. Fill it from the bottom up, keep light things high and use a step stool.",
                    (true, false) => "The top row is above easy reach. Keep light things up there and use a step stool.",
                    (false, true) => "This rack is tall for its depth. Fill it from the bottom up.",
                    _ => null,
                },
            },
        ];

        // The steps count the screws; the totals are the plan's own, so both can never drift apart unnoticed.
        var (steps, numbered, counted) = StepListBuilder.Build(parts, defs, [.. hardware.Select(h => h with { Quantity = 0 })]);
        if (!counted.SequenceEqual(hardware))
            throw new InvalidOperationException("The steps' screws don't add up to the hardware list.");
        return (
            [.. steps.Select(s => s with { PartNumbers = [.. s.PartNumbers.Order(StringComparer.Ordinal)] })],
            [.. numbered.Select(p => p with { Explode = PulledApart(p) })
                .OrderBy(p => p.Step).ThenBy(p => p.Id, StringComparer.Ordinal)]);

        // ---- the brace or the wall ----
        StepDef Anchored() => new("Anchor", "Anchor the rack",
            $"With a helper, set the rack against the wall. Drive one 1/4 x 3 1/2\" structural screw through the top back stringer ({plain}) into each stud behind it, about {ToteWallGenerator.WallScrewCount(g)} in all.")
        {
            Key = "attach-to-wall", People = 2, WorksOn = p => p.Id == "stringer-top-back", Picture = new() { View = Whole },
            Hardware = [(ToteWallGenerator.WallScrew, ToteWallGenerator.WallScrewCount(g))],
            Check = "Every screw bites a stud, not only drywall.",
            Caution = "Find the studs first. Drywall anchors alone will not hold a loaded rack.",
        };

        StepDef[] Braced()
        {
            var first = parts.First(p => p.Id == "brace-1");
            var one = g.Braces.Count == 1;
            var all = parts.Where(p => Is(p, "brace-")).Select(p => p.Id).ToList();
            return
            [
                new("Brace", one ? "Mark the brace" : "Mark the braces",
                    $"Hold a {(boardFeet > 8 ? $"2x4 at least {boardFeet:0} ft long" : "2x4")} flat across the back of {braces.FirstBays}. Run it from the bottom of the left end upright to the top of the right one. From the front, pencil a line on the 2x4 along the outside of each end upright.")
                {
                    Key = "mark-braces", People = 2,
                    Picture = new()
                    {
                        View = Front, From = AtTheBack, Props = [Uncut(first)],
                        // From the front, where the words say left and right.
                        Focus = new(new(0, 0, 0), new(Math.Min(g.OverallWidth, first.Min.X + first.Size.X + 6), g.OverallHeight, g.OverallDepth)),
                    },
                },
                new("Brace", one ? "Cut the brace" : "Cut the braces", braces.Cut)
                {
                    Key = "cut-braces", WorksOn = p => Is(p, "brace-"), Lines = braces.Sections,
                    Picture = new()
                    {
                        View = Behind, Moves = [new(all, new(0, 0, -30))],
                        Focus = new(new(0, 0, -30), new(g.OverallWidth, g.OverallHeight, g.OverallDepth + 30)),
                    },
                },
                new("Brace", one ? "Screw on the brace" : "Screw on the braces",
                    $"Set {(one ? $"the brace ({braces.First})" : "each brace")} back in place and drive two 3\" screws into every upright it crosses.")
                {
                    Key = "screw-braces", Adds = p => Is(p, "brace-"), Picture = new() { View = Behind, From = AtTheBack },
                    Hardware = [(ToteWallGenerator.ThreeInchScrew, g.Braces.Sum(b => 2 * (b.Bays + 1)))],
                    Caution = "Brace the rack before you load it. Without a brace it leans sideways under weight.",
                },
            ];
        }

        // ---- the pictures ----

        // Everything cut so far, laid flat on an upright page: stringers across the top, uprights and rails under them.
        StepPicture Page(Func<Part, bool> which)
        {
            var uprights = parts.Where(p => Is(p, "upright-")).ToList();
            var railRows = (rails + RailsPerRow - 1) / RailsPerRow;
            var under = Math.Max(g.UprightLength, railRows * (g.FrameDepth + PageGap));
            var width = Math.Max(g.OverallWidth, uprights.Count * UprightSpace + 2 * PageGap + Math.Min(RailsPerRow, rails) * RailSpace);
            var moves = new List<PictureMove>();

            moves.AddRange(uprights.Select((p, i) =>
                Laid(p, Axis.Y, 90, new((i + 0.5m) * UprightSpace, under - g.UprightLength / 2, 0))));
            moves.AddRange(parts.Where(p => Is(p, "rail-")).Select((p, i) => Laid(p, Axis.X, -90, new(
                uprights.Count * UprightSpace + 2 * PageGap + (i % RailsPerRow + 0.5m) * RailSpace,
                under - i / RailsPerRow * (g.FrameDepth + PageGap) - g.FrameDepth / 2, 0))));
            moves.AddRange(parts.Where(p => Is(p, "stringer-")).OrderBy(p => Is(p, "stringer-bottom-") ? 1 : 0).Reverse().Select((p, i) =>
                Laid(p, Axis.X, 90, new(g.OverallWidth / 2, under + PageGap + (i + 0.5m) * StringerSpace, 0))));

            var shown = parts.Where(which).Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
            return new()
            {
                View = Straight, Moves = [.. moves.Where(m => shown.Contains(m.PartIds[0]))],
                Focus = new(new(0, 0, -2), new(width, under + PageGap + 4 * StringerSpace, 4)),
            };
        }

        // Uprights standing side by side, seen on edge, with a line across them at every rail top.
        StepPicture SideBySide(Func<Part, bool> which)
        {
            var all = parts.Where(p => Is(p, "upright-")).ToList();
            var side = g.Thickness + 0.125m;   // a hair of light between them
            var moves = all.Select((p, i) => (Part: p, X: i * side)).Where(x => which(x.Part)).ToList();
            var right = moves[^1].X + g.Thickness;
            return new()
            {
                View = Straight, Key = "Draw these lines in pencil",
                Moves = [.. moves.Select(m => new PictureMove([m.Part.Id], new Vec3(m.X - m.Part.Min.X, -g.Thickness, -m.Part.Min.Z)))],
                Marks = [.. marks.Select(y => new PictureMark(new(moves[0].X, y, g.Width + 0.25m), new(right + MarkRun, y, g.Width + 0.25m), Cut(y), Measure: false))],
                Focus = new(new(-4, -1, 0), new(all.Count * side + 26, g.UprightLength + 2, g.Width)),
            };
        }

        // What is there of both frames lies on its back in front of where the rack will stand, the front one on top.
        StepPicture OnTheFloor(Func<Part, bool> which)
        {
            var back = parts.First(p => p.Id == "stringer-bottom-back").Min.Z + g.Width / 2;
            var front = parts.First(p => p.Id == "stringer-bottom-front").Min.Z + g.Width / 2;
            var feet = 16 + g.OverallHeight;   // the frames' bottom edges, toward the reader
            PictureMove Lying(string side, decimal z, decimal lift) => new(
                [.. parts.Where(which).Where(p => (Is(p, "stringer-") || Is(p, "upright-")) && Is(p, "", side)).Select(p => p.Id)],
                new(0, g.Width / 2 + lift, feet - z), new(Axis.X, new(0, 0, z), -90));
            return new()
            {
                View = OverFloor, From = Above, Moves = [.. new[] { Lying("-back", back, 0), Lying("-front", front, g.Width + 0.125m) }.Where(m => m.PartIds.Count > 0)],
                Focus = new(new(0, 0, feet - g.OverallHeight), new(g.OverallWidth, 2 * g.Width, g.OverallHeight)),
            };
        }

        StepPicture FirstBay() => new()
        {
            View = Close, From = InFront,
            Focus = new(new(0, 0, 0), new(
                g.Pitch + g.Thickness, Math.Min(g.OverallHeight, g.RailTops[0] + g.Tote.HeightWithLid), g.OverallDepth + 6)),
        };

        Vec3? PulledApart(Part p) =>
            Is(p, "tote-") ? new(0, 0, 66)
            : Is(p, "rail-") ? new(0, 0, 22)
            : Is(p, "brace-") ? new(0, 0, -20)
            : Is(p, "", "-front") ? new(0, 0, 46)
            : null;

        // A little longer than the brace: held up to be marked, not cut yet.
        Part Uncut(Part brace)
        {
            const decimal extra = 3m;
            var (cos, sin) = brace.Rotation!.CosSin();
            var length = brace.Length + extra;
            return brace with
            {
                Id = "uncut-brace", Name = "2x4, not cut yet", Letter = braces.First, Length = length, Cuts = [], Role = PartRole.Context, Step = null, Explode = null,
                Min = new(brace.Min.X - extra / 2 * cos, brace.Min.Y - extra / 2 * sin, brace.Min.Z),
            };
        }
    }

    /// <summary>One tote on the floor with its two measurements.</summary>
    private static StepPicture MeasuredTote(ToteWallGeometry g, Part tote)
    {
        var (left, right) = (tote.Min.X, tote.Min.X + g.Tote.RimWidth);
        var (face, side) = (tote.Min.Z + g.Tote.Depth + 0.25m, left - 2.5m);
        var across = g.Tote.LipHeight * 0.75m;
        return new()
        {
            View = Low, Moves = [new([tote.Id], new(0, -tote.Min.Y, 0))],
            Marks =
            [
                new(new(left, across, face), new(right, across, face), InchFormatter.Format(g.Tote.RimWidth)),
                new(new(side, 0, face), new(side, g.Tote.LipHeight, face), InchFormatter.Format(g.Tote.LipHeight)),
            ],
            Focus = new(new(left - 11, 0, tote.Min.Z), new(g.Tote.RimWidth + 14, g.Tote.HeightWithLid + 3, g.Tote.Depth)),
        };
    }

    /// <summary>The part turned about its own middle, with that middle put at <paramref name="at"/>.</summary>
    private static PictureMove Laid(Part part, Axis about, decimal degrees, Vec3 at)
    {
        var middle = new Vec3(part.Min.X + part.Size.X / 2, part.Min.Y + part.Size.Y / 2, part.Min.Z + part.Size.Z / 2);
        return new([part.Id], new(at.X - middle.X, at.Y - middle.Y, at.Z - middle.Z), new(about, middle, degrees));
    }

    /// <summary>How the brace steps name the bays each brace covers and the lengths to expect.</summary>
    private sealed class BraceWords
    {
        public BraceWords(ToteWallGeometry g, IReadOnlyList<Part> parts, IReadOnlyDictionary<string, string> letters)
        {
            if (g.Braces.Count == 0)
                return;

            var named = g.Braces.Select((b, i) =>
                (b.Bays, From: b.FirstUpright + 1, To: b.FirstUpright + b.Bays, b.Length, Letter: letters[parts.First(p => p.Id == $"brace-{i + 1}").PartNumber])).ToList();
            var first = named[0];
            var lengths = named.Select(b => (b.Letter, Text: InchFormatter.Format(b.Length))).Distinct().ToList();
            var about = lengths.Count == 1 ? lengths[0].Text : string.Join(" and ", lengths.Select(l => $"{l.Text} ({l.Letter})"));
            var equal = named.All(b => b.Bays == first.Bays);

            First = first.Letter;
            FirstBays = first.Bays == g.Bays ? "the rack" : first.Bays == 1 ? "the first bay" : $"the first {first.Bays} bays";
            Sections = equal ? [] :
            [
                .. named.Select(b => b.Bays switch
                {
                    1 => $"bay {b.From} ({b.Letter})",
                    2 => $"bays {b.From} and {b.To} ({b.Letter})",
                    _ => $"bays {b.From} to {b.To} ({b.Letter})",
                }),
            ];
            Cut = (named.Count, equal, first.Bays) switch
            {
                (1, _, _) => $"Cut on the lines to make the brace ({First}). It should measure about {about} on its longer side.",
                (2, true, 1) => Rest("then mark and cut the second across the other bay the same way."),
                (2, true, var bays) => Rest($"then mark and cut the second across the other {bays} bays the same way."),
                (_, true, 1) => Rest("then mark and cut one for each other bay the same way."),
                (_, true, var bays) => Rest($"then mark and cut one for each other group of {bays} bays the same way."),
                _ => $"Cut on the lines to make the first brace ({First}). Mark and cut the rest the same way, one for each group of bays below. They should measure about {about} on the longer side.",
            };

            string Rest(string how) =>
                $"Cut on the lines to make the first brace ({First}), {how} They should measure about {about} on the longer side.";
        }

        public string First { get; } = "";
        public string FirstBays { get; } = "";
        public string Cut { get; } = "";

        /// <summary>Each brace's bays, when they aren't all the same.</summary>
        public string[] Sections { get; } = [];
    }
}
