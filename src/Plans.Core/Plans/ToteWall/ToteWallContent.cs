using Plans.Core.Engine;
using Plans.Core.Results;

namespace Plans.Core.Plans.ToteWall;

internal static class ToteWallContent
{
    public static IReadOnlyList<PlanTool> Tools { get; } = Array.AsReadOnly<PlanTool>(
    [
        new("Saw for crosscuts", "Miter saw for the uprights, stringers, rails and braces.", ToolNeed.Required,
            "A circular saw and a speed square will do the same job."),
        new("Saw for ripping", "Table saw with a fence and a push stick to rip the rails.", ToolNeed.Helpful,
            "Use a circular saw with a rip guide or turn off Rip rails and use whole 2x4s."),
        new("Drill and driver", "Impact driver for the construction screws, drill for any pilot holes.", ToolNeed.Required,
            "One drill/driver does both, just slower."),
        new("Measure and mark", "Tape measure, speed square and a pencil to mark the rail heights.", ToolNeed.Required),
        new("Clamps", "Two clamps to gang the uprights while you transfer marks.", ToolNeed.Helpful,
            "Tape the uprights edge to edge."),
        new("Level", "A 4 ft level to set the rack level side to side and front to back.", ToolNeed.Required,
            "Use a 2 ft level and check in two spots."),
        new("Stud finder", "Find every stud along the top stringer when screwing the rack to the wall.", ToolNeed.Helpful,
            "Borrow a stud finder for the wall-mounted build."),
        new("Safety", "Safety glasses and hearing protection for every cut.", ToolNeed.Required),
    ]);

    public static IReadOnlyList<FinishingNote> Finishing { get; } = Array.AsReadOnly<FinishingNote>(
    [
        new("Leave it bare.", "It's a storage rack, and the totes do the work."),
        new("Smooth the edges.", "Knock off sharp edges and splinters on the front uprights with sandpaper, where hands and totes rub."),
        new("Painting or sealing?", "Let pressure-treated lumber dry out first, and do it before the totes go in."),
    ]);

    public static IReadOnlyList<PlanQuestion> Questions { get; } = Array.AsReadOnly<PlanQuestion>(
    [
        new("Which totes fit?", "The plan is drawn around a measured Greenmade 27 gal tote. The others in the list use store-listing sizes, so measure yours before you cut. For a different tote with a wide enough lip, pick Custom and type its sizes, and the rails move to suit it."),
        new("Where should heavy totes go?", "Each tote hangs by its lip on two rails, and each rail is held by four 2 1/2 in construction screws. Keep the heavy totes on the bottom rows and light ones up top."),
        new("Do I need to anchor it to the wall?", "Free-standing is the default: diagonal bracing across the back stops it racking side to side. If the size controls warn that it could tip, screw it to the wall. Where kids climb on things, screw it to the wall at any size."),
        new("What wood should I use?", "Standard 2x4s. Pick the straightest boards in the stack, and boards with few knots for the rails. Use pressure-treated boards for the two bottom stringers if the rack stands on concrete."),
        new("Can I make it roll?", "Casters raise a tall, loaded rack and let it shift, and the plan's tip check doesn't cover that. If it has to move, unload it and walk it with a helper."),
        new("How do I change the size later?", "Open your saved link: every setting is in it. Change bays or rows and every list updates. Adding bays later means new, longer stringers. Adding rows means new, taller uprights."),
    ]);

    public static IReadOnlyList<GlanceFact> Glance(ToteWallGeometry g, bool ripRails, IReadOnlyList<AssemblyStep> steps)
    {
        var stand = steps.Single(step => step.TitleKey == "stand-frames");
        return
        [
            new("skill", "Beginner+", ripRails ? "New skill: ripping rails to width" : "Straight cuts and screws"),
            new("people", "2 to stand it up", g.FreeStanding
                ? $"A second pair of hands for step {stand.Number}."
                : $"A second pair of hands for step {stand.Number}, before you screw the rack to the wall."),
        ];
    }

    public static IReadOnlyList<AssemblyNote> Assembly(
        IReadOnlyList<Part> parts, IReadOnlyDictionary<string, string> partLetters)
    {
        // Identical cuts share a number, even when they do different jobs. The id keeps the job.
        var uses = new List<(string Letter, string Job, string Text)>();
        Add("upright-", "uprights", "Uprights stand between the stringers, one bay apart.");
        Add("stringer-", "stringers", "Top and bottom stringers make two matching frames, back and front.");
        Add("rail-", "rails", "Rails join the frames and carry the totes.");
        Add("brace-", "braces", "Diagonal bracing across the back frame stops it racking.");

        // Describe each letter once, then keep letters with the same sentence together.
        return uses.GroupBy(use => use.Letter)
            .GroupBy(group => group.Count() == 1
                ? group.First().Text
                : $"Use these matching pieces for {string.Join(" and ", group.Select(use => use.Job))}.")
            .Select(note => new AssemblyNote(note.Select(group => group.Key), note.Key))
            .ToArray();

        void Add(string prefix, string job, string text)
        {
            var letters = parts
                .Where(part => part.Id.StartsWith(prefix, StringComparison.Ordinal))
                .Select(part => partLetters[part.PartNumber])
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal);
            foreach (var letter in letters)
                uses.Add((letter, job, text));
        }
    }
}
