using Plans.Core.Engine;
using Plans.Core.Results;
using Plans.Core.Units;

namespace Plans.Core.Plans.ToteWall;

/// <summary>
/// The tote wall's build in up to 15 steps in 5 phases, one action each, with the words a builder
/// reads (EP-Tote-Wall/CR-09, TW-D16 as amended).
/// </summary>
internal static class ToteWallSteps
{
    public static (List<AssemblyStep> Steps, List<Part> Parts) Build(
        ToteWallGeometry g, bool ripRails, IReadOnlyList<Part> parts, IReadOnlyDictionary<string, string> letters)
    {
        static bool Is(Part p, string prefix, string? suffix = null) =>
            p.Id.StartsWith(prefix, StringComparison.Ordinal) && (suffix is null || p.Id.EndsWith(suffix, StringComparison.Ordinal));
        static bool FirstRail(Part p) => p.Id is "rail-b1-r1-L" or "rail-b1-r1-R";
        static bool FirstTote(Part p) => p.Id == "tote-b1-r1";
        static bool LaterRail(Part p) => Is(p, "rail-") && !FirstRail(p);
        static bool LaterTote(Part p) => Is(p, "tote-") && !FirstTote(p);

        string LetterOf(Func<Part, bool> which) => letters[parts.First(which).PartNumber];
        string Cut(decimal inches) => InchFormatter.Format(inches);

        var upright = LetterOf(p => Is(p, "upright-"));
        var rail = LetterOf(p => Is(p, "rail-"));
        var plain = parts.Where(p => Is(p, "stringer-") && p.Stock == ToteWallV1.StudStock).ToList();
        var treated = parts.Where(p => Is(p, "stringer-") && p.Stock == ToteWallV1.TreatedStock).ToList();
        var stringerWords = treated.Count == 0
            ? $"{plain.Count} stringers ({letters[plain[0].PartNumber]})"
            : $"{plain.Count} stringers ({letters[plain[0].PartNumber]}) and {treated.Count} treated stringers ({letters[treated[0].PartNumber]})";
        var backStringers = treated.Count == 0
            ? $"both back stringers ({letters[plain[0].PartNumber]}) flat on the floor"
            : $"the back stringers flat on the floor, the treated one ({letters[treated[0].PartNumber]}) at the bottom and the other ({letters[plain[0].PartNumber]}) at the top";

        var rails = 2 * g.Bays * g.Rows;
        var marks = string.Join(", ", g.RailTops.Select(top => Cut(top - g.Thickness)));
        var braces = parts.Where(p => Is(p, "brace-")).GroupBy(p => p.PartNumber)
            .Select(group => (Letter: letters[group.Key], Length: Cut(group.First().Length))).ToList();
        var braceCaption = braces.Count == 1
            ? $"Cut each brace ({braces[0].Letter}) at {braces[0].Length}, both ends plumb, then screw it to every upright it crosses."
            : $"Cut each brace at {string.Join(" and ", braces.Select(b => $"{b.Length} ({b.Letter})"))}, both ends plumb, then screw each to every upright it crosses.";
        var railAttach = ripRails
            ? $"Screw a rail ({rail}) to the inside face of each upright in bay 1, its top on your mark. Factory edge up: the tote lip rides on it."
            : $"Screw a rail ({rail}) on edge to the inside face of each upright in bay 1, its top on your mark.";

        // ---- the steps in order (requirement 1) ----
        List<StepDef> defs =
        [
            new("Cut", "Check your tote",
                $"Measure one tote: {Cut(g.Tote.RimWidth)} across the lip, lip {Cut(g.Tote.LipHeight)} up from the floor. Same numbers? Carry on.")
            {
                Key = "check-tote", WorksOn = FirstTote,
                Check = "Different numbers: switch to Custom tote on the plan before you cut.",
            },
            new("Cut", "Rip the rail stock",
                $"Rip each rail board in half lengthwise, to two strips {Cut(parts.First(p => Is(p, "rail-")).Width)} wide.")
            {
                Key = "rip-rails", When = ripRails, WorksOn = p => Is(p, "rail-"),
                Caution = "Table saw rip: use the fence and a push stick, and keep hands clear of the blade line.",
            },
            new("Cut", "Cut the uprights",
                $"Set a stop block at {Cut(g.UprightLength)} and cut all {2 * (g.Bays + 1)} uprights ({upright}) to match.")
            { Key = "cut-uprights", WorksOn = p => Is(p, "upright-") },
            new("Cut", "Cut stringers and rails",
                $"Cut {stringerWords} at {Cut(g.OverallWidth)}, then {rails} rails ({rail}) at {Cut(g.FrameDepth)} on a stop block.")
            { Key = "cut-stringers-and-rails", WorksOn = p => Is(p, "stringer-") || Is(p, "rail-") },
            new("Cut", "Mark the rail heights",
                $"Mark each rail top on one upright ({upright}), measured from its bottom end: {marks}. Gang the uprights and transfer the marks.")
            {
                Key = "mark-rail-heights", WorksOn = p => Is(p, "upright-"),
                Check = "Every mark is measured from the bottom end, never the top.",
            },
            new("Frames", "Lay out the back frame", $"Lay {backStringers}, {Cut(g.UprightLength)} apart.")
            { Key = "lay-out-back-frame", Adds = p => Is(p, "stringer-", "-back") },
            new("Frames", "Screw in the uprights",
                $"Set each upright ({upright}) between the stringers, {Cut(g.BayOpening)} apart, and drive two 3\" screws through each stringer into it.")
            {
                Key = "screw-in-uprights", Adds = p => Is(p, "upright-", "-back"), Uses = [ToteWallGenerator.ThreeInchScrew],
                Check = "Measure both diagonals. They should match within 1/16\".",
            },
            new("Frames", "Build the front frame",
                "Build the front frame the same way, on top of the back one so the uprights line up.")
            {
                Key = "build-front-frame", Adds = p => Is(p, "stringer-", "-front") || Is(p, "upright-", "-front"),
                Uses = [ToteWallGenerator.ThreeInchScrew],
            },
            new("Rails", "Stand the frames",
                $"Stand both frames up, {Cut(g.FrameDepth)} apart, back to front. This takes two people.")
            { Key = "stand-frames", People = 2 },
            new("Rails", "Fit the first pair of rails", railAttach)
            { Key = "fit-first-rails", Adds = FirstRail, Uses = [ToteWallGenerator.TwoAndAHalfInchScrew] },
            new("Rails", "Test-fit one tote", "Slide one tote in on the first rails before you go further.")
            {
                Key = "test-fit-tote", Adds = FirstTote,
                Check = $"It should slide with about {Cut(g.RimToUpright)} of play each side. If it is tight, check the rail height.",
            },
            new("Rails", "Fit the rest of the rails", "Work row by row from the bottom, four 2 1/2\" screws per rail.")
            {
                Key = "fit-rest-of-rails", When = parts.Any(LaterRail), Adds = LaterRail,
                Uses = [ToteWallGenerator.TwoAndAHalfInchScrew],
            },
            g.FreeStanding
                ? new("Brace", "Brace the back", braceCaption)
                {
                    Key = "brace-back", Adds = p => Is(p, "brace-"), Uses = [ToteWallGenerator.ThreeInchScrew],
                    Caution = "Brace it before you load it. An unbraced rack racks sideways under weight.",
                }
                : new("Anchor", "Attach the rack to the wall",
                    $"Screw the top back stringer into each wall stud with 1/4 x 3 1/2\" structural screws, {ToteWallGenerator.WallScrewCount(g)} in all.")
                {
                    Key = "attach-to-wall", Uses = [ToteWallGenerator.WallScrew],
                    Caution = "Find the studs first. Drywall anchors alone will not hold a loaded rack.",
                },
            new("Totes", "Square and level",
                "Check the rack is level side to side and front to back. Shim under the bottom stringers if it rocks.")
            { Key = "square-and-level" },
            new("Totes", "Load the totes", "Slide the totes in. Heavy ones go low.")
            {
                Key = "load-totes", When = parts.Any(LaterTote), Adds = LaterTote,
                Caution = g.TopRailTop > ToteWallV1.ReachLimit
                    ? "The top row is above easy reach. Keep light things up there and use a step stool."
                    : null,
            },
        ];

        var (steps, numbered, _) = StepListBuilder.Build(parts, defs);
        return (
            [.. steps.Select(s => s with { PartNumbers = [.. s.PartNumbers.Order(StringComparer.Ordinal)] })],
            [.. numbered.OrderBy(p => p.Step).ThenBy(p => p.Id, StringComparer.Ordinal)]);
    }
}
