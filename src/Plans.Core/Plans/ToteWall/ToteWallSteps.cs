using Plans.Core.Results;
using Plans.Core.Units;

namespace Plans.Core.Plans.ToteWall;

/// <summary>
/// The tote wall's build in up to 15 steps in 5 phases, one action each, with the words a builder
/// reads (EP-Tote-Wall/CR-09, TW-D16 as amended). Gives each part the number of the step that installs it.
/// </summary>
internal static class ToteWallSteps
{
    /// <summary>One step before numbering. A step that exists to add parts drops out when it has none to add.</summary>
    private sealed record Def(
        string Key, string Phase, string Title, string Caption,
        Func<Part, bool>? Adds = null, bool ExistsToAdd = false, Func<Part, bool>? WorksOn = null,
        string[]? Hardware = null, string? Check = null, string? Caution = null, int People = 1);

    public static (List<AssemblyStep> Steps, List<Part> Parts) Build(
        ToteWallGeometry g, bool ripRails, IReadOnlyList<Part> parts, IReadOnlyDictionary<string, string> letters)
    {
        static bool Is(Part p, string prefix, string? suffix = null) =>
            p.Id.StartsWith(prefix, StringComparison.Ordinal) && (suffix is null || p.Id.EndsWith(suffix, StringComparison.Ordinal));
        static bool FirstRail(Part p) => p.Id is "rail-b1-r1-L" or "rail-b1-r1-R";
        static bool FirstTote(Part p) => p.Id == "tote-b1-r1";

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
        List<Def> defs =
        [
            new("check-tote", "Cut", "Check your tote",
                $"Measure one tote: {Cut(g.Tote.RimWidth)} across the lip, lip {Cut(g.Tote.LipHeight)} up from the floor. Same numbers? Carry on.",
                WorksOn: FirstTote, Check: "Different numbers: switch to Custom tote on the plan before you cut."),
            new("rip-rails", "Cut", "Rip the rail stock",
                $"Rip each rail board in half lengthwise, to two strips {Cut(parts.First(p => Is(p, "rail-")).Width)} wide.",
                WorksOn: p => Is(p, "rail-"),
                Caution: "Table saw rip: use the fence and a push stick, and keep hands clear of the blade line."),
            new("cut-uprights", "Cut", "Cut the uprights",
                $"Set a stop block at {Cut(g.UprightLength)} and cut all {2 * (g.Bays + 1)} uprights ({upright}) to match.",
                WorksOn: p => Is(p, "upright-")),
            new("cut-stringers-and-rails", "Cut", "Cut stringers and rails",
                $"Cut {stringerWords} at {Cut(g.OverallWidth)}, then {rails} rails ({rail}) at {Cut(g.FrameDepth)} on a stop block.",
                WorksOn: p => Is(p, "stringer-") || Is(p, "rail-")),
            new("mark-rail-heights", "Cut", "Mark the rail heights",
                $"Mark each rail top on one upright ({upright}), measured from its bottom end: {marks}. Gang the uprights and transfer the marks.",
                WorksOn: p => Is(p, "upright-"), Check: "Every mark is measured from the bottom end, never the top."),
            new("lay-out-back-frame", "Frames", "Lay out the back frame",
                $"Lay {backStringers}, {Cut(g.UprightLength)} apart.",
                Adds: p => Is(p, "stringer-", "-back")),
            new("screw-in-uprights", "Frames", "Screw in the uprights",
                $"Set each upright ({upright}) between the stringers, {Cut(g.BayOpening)} apart, and drive two 3\" screws through each stringer into it.",
                Adds: p => Is(p, "upright-", "-back"), Hardware: [ToteWallGenerator.ThreeInchScrew],
                Check: "Measure both diagonals. They should match within 1/16\"."),
            new("build-front-frame", "Frames", "Build the front frame",
                "Build the front frame the same way, on top of the back one so the uprights line up.",
                Adds: p => Is(p, "stringer-", "-front") || Is(p, "upright-", "-front"), Hardware: [ToteWallGenerator.ThreeInchScrew]),
            new("stand-frames", "Rails", "Stand the frames",
                $"Stand both frames up, {Cut(g.FrameDepth)} apart, back to front. This takes two people.", People: 2),
            new("fit-first-rails", "Rails", "Fit the first pair of rails", railAttach,
                Adds: FirstRail, Hardware: [ToteWallGenerator.TwoAndAHalfInchScrew]),
            new("test-fit-tote", "Rails", "Test-fit one tote",
                "Slide one tote in on the first rails before you go further.",
                Adds: FirstTote,
                Check: $"It should slide with about {Cut(g.RimToUpright)} of play each side. If it is tight, check the rail height."),
            new("fit-rest-of-rails", "Rails", "Fit the rest of the rails",
                "Work row by row from the bottom, four 2 1/2\" screws per rail.",
                Adds: p => Is(p, "rail-") && !FirstRail(p), ExistsToAdd: true, Hardware: [ToteWallGenerator.TwoAndAHalfInchScrew]),
        ];

        defs.Add(g.FreeStanding
            ? new("brace-back", "Brace", "Brace the back", braceCaption,
                Adds: p => Is(p, "brace-"), Hardware: [ToteWallGenerator.ThreeInchScrew],
                Caution: "Brace it before you load it. An unbraced rack racks sideways under weight.")
            : new("attach-to-wall", "Anchor", "Attach the rack to the wall",
                $"Screw the top back stringer into each wall stud with 1/4 x 3 1/2\" structural screws, {ToteWallGenerator.WallScrewCount(g)} in all.",
                Hardware: [ToteWallGenerator.WallScrew],
                Caution: "Find the studs first. Drywall anchors alone will not hold a loaded rack."));

        defs.Add(new("square-and-level", "Totes", "Square and level",
            "Check the rack is level side to side and front to back. Shim under the bottom stringers if it rocks."));
        defs.Add(new("load-totes", "Totes", "Load the totes",
            "Slide the totes in. Heavy ones go low.",
            Adds: p => Is(p, "tote-") && !FirstTote(p), ExistsToAdd: true,
            Caution: g.TopRailTop > ToteWallV1.ReachLimit
                ? "The top row is above easy reach. Keep light things up there and use a step stool."
                : null));

        if (!ripRails)
            defs.RemoveAt(1);

        // ---- number them, dropping the steps with nothing to add ----
        var kept = defs.Where(d => !d.ExistsToAdd || parts.Any(d.Adds!)).ToList();
        var stepOf = new Dictionary<string, int>(StringComparer.Ordinal);
        var steps = new List<AssemblyStep>();
        foreach (var (def, index) in kept.Select((d, i) => (d, i)))
        {
            var number = index + 1;
            var added = def.Adds is null ? [] : parts.Where(def.Adds).ToList();
            foreach (var part in added)
                stepOf[part.Id] = number;

            steps.Add(new AssemblyStep
            {
                Number = number,
                TitleKey = def.Key,
                Title = def.Title,
                PartNumbers = [.. added.Select(p => p.PartNumber).Distinct().Order(StringComparer.Ordinal)],
                HardwareCodes = def.Hardware ?? [],
                Phase = def.Phase,
                Caption = def.Caption,
                Check = def.Check,
                Caution = def.Caution,
                People = def.People,
                WorksOn = def.WorksOn is null ? [] : [.. parts.Where(def.WorksOn).Select(p => p.Id)],
            });
        }

        var ordered = parts.Select(p => p with { Step = stepOf[p.Id] })
            .OrderBy(p => p.Step).ThenBy(p => p.Id, StringComparer.Ordinal).ToList();
        return (steps, ordered);
    }
}
