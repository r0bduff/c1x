using Plans.Core.Engine;
using Plans.Core.Results;

namespace Plans.Core.Plans.FileCabinetWorkbench;

/// <summary>The workbench's written content (EP-File-Cabinet-Workbench/ST-02 Req 10, EP-Plan-Engine/CR-27).</summary>
internal static class FileCabinetWorkbenchContent
{
    public static IReadOnlyList<PlanTool> Tools { get; } = Array.AsReadOnly<PlanTool>(
    [
        new("Circular saw and a straight guide", "Ripping and crosscutting the plywood, MDF and laminate", ToolNeed.Required,
            "Most home centers will rip the sheets to width for you if you bring the sheet layout."),
        new("Miter saw", "Cutting the 2x4s, the 4x4 feet and the trim's miters", ToolNeed.Helpful,
            "A circular saw and a speed square do it too; cut a 4x4 from two sides."),
        new("Drill and driver", "Pilot holes, countersinks and every screw", ToolNeed.Required,
            "One drill works if you swap between the drill bit and the driver bit."),
        new("Pocket hole jig", "Drilling the pocket holes that join the box", ToolNeed.Required,
            "A single-hole jig does the job, one hole at a time."),
        new("Countersink bit", "Setting screw heads flush in the plywood and MDF", ToolNeed.Required),
        new("Router and a flush-trim bit", "Trimming the laminate flush with the trim", ToolNeed.Required,
            "A small laminate trimmer does the same job."),
        new("J-roller", "Rolling the laminate down", ToolNeed.Required, "A rolling pin, pressed hard, works too."),
        new("Paint roller or brush", "Spreading the contact cement", ToolNeed.Required, "A cheap foam roller you throw away after."),
        new("Level and square", "Checking the box, the base and the saw shelf", ToolNeed.Required,
            "A long straight board checks flat in place of a long level."),
        new("Hammer and a nail set", "Nailing on the trim and the shelf band", ToolNeed.Required,
            "A brad nailer is faster if you have one."),
        new("Wrench or socket set", "Bolting down the saw", ToolNeed.Required),
        new("Clamps", "Holding the feet for cutting and the strips while the screws go in", ToolNeed.Helpful),
    ]);

    public static IReadOnlyList<FinishingNote> Finishing { get; } = Array.AsReadOnly<FinishingNote>(
    [
        new("Ease the trim", "Ease the sharp edges of the trim and the laminate with sandpaper or a file."),
        new("Seal the plywood", "Seal the plywood's back edges with a coat of clear finish so shop spills don't soak in."),
        new("Seal the bottom", "On a concrete floor, seal the bottom of each foot, or of the frame if it sits on the floor, so it doesn't soak up damp."),
    ]);

    public static IReadOnlyList<PlanQuestion> Questions { get; } = Array.AsReadOnly<PlanQuestion>(
    [
        new("What cabinets work?", "Any desk pedestal or small file cabinet that stands on its own, 12 to 18 in wide, 18 to 30 in deep and 24 to 30 in tall. Used ones are often cheap secondhand. Measure the largest one and enter its size; every bay is cut to fit it."),
        new("Do I build any drawers?", "No. The cabinets come with their drawers, are made to last, and slide in and out of their bays."),
        new("How tall should a workbench be?", "Many people like the top near their wrist with their arms hanging, often 34 to 38 in. This plan's height comes from your cabinets and the base height, so check it on the plan before you build."),
        new("How high is the counter?", "Your cabinet height plus the base and about 2 1/2 in for the box and the top: 37 1/16 in with 27 1/2 in cabinets on the 7 in base."),
        new("Do the drawers still open?", "Yes. Each cabinet slides into its own bay with room each side and above, and the top and its trim sit clear of the top drawer."),
        new("What is the miter saw station?", "A lower shelf between two units that holds a miter saw with its table level with the counter, so long boards rest on both sides. The shop vac parks underneath."),
        new("Why laminate on top?", "It's hard, smooth and easy to wipe clean, and glue and paint pop off it. The MDF under it keeps it flat."),
        new("Can I take a cabinet out later?", "Yes. Nothing holds a cabinet in: slide it out of its bay the way it went in."),
    ]);

    public static IReadOnlyList<GlanceFact> Glance { get; } = Array.AsReadOnly<GlanceFact>(
    [
        new("people", "2 for lifting", "One person for most steps; a helper to stand the box and slide cabinets in"),
        new("time", "One to two weekends"),
        new("skill", "Beginner plus", "New skill: ripping plywood against a straight guide"),
    ]);

    // In build order. U and V are the shorter right halves of the laminate and front trim (FC-D54).
    private static readonly (string[] Letters, string Text)[] Notes =
    [
        (["H", "J"], "The base frame lifts the box off the floor, with a cross piece under each strip to carry it, and stops 3 in short of the front so your toes fit under the counter."),
        (["L"], "The 4x4 feet stand in the frame's inside corners, so the frame and the box both bear on them, and you can shim under them on an uneven floor. A bench over 6 ft long gets a pair in the middle too."),
        (["A", "B"], "The sides sit outside the bottom, so the bottom carries the cabinets and the sides carry the top. Pocket screws from hidden faces join them."),
        (["D"], "A strip stands at the front and the back of every gap, so the top is held at the corners of every bay."),
        (["C"], "The top covers the sides and strips, and sits clear of the cabinets."),
        (["Q"], "The MDF top is glued and screwed to the plywood top, for a thick, flat counter."),
        (["M", "T", "V"], "The 1x2 trim wraps the front and both ends of the top and covers the plywood and MDF edges."),
        (["F", "G", "U"], "Plastic laminate, stuck down with contact cement and trimmed flush, gives a hard, smooth face that glue and paint wipe off."),
        (["E", "K"], "The saw shelf sits on two cleats, set so the saw's table lands level with the counter."),
        (["N"], "The pine band covers the saw shelf's front edge."),
    ];

    private const string SidesOnBottom =
        "The sides stand on the bottom and hold up the top, so the weight goes straight down through them to the base. Pocket screws from hidden faces join them.";

    /// <summary>Version 2's answers: its counter height is an input and the feet make up the rest (FC-D58).</summary>
    public static IReadOnlyList<PlanQuestion> QuestionsV2 { get; } = Array.AsReadOnly<PlanQuestion>(
    [
        .. Questions.Select(q => q.Question switch
        {
            "How tall should a workbench be?" => q with { Answer = "Many people like the top near their wrist with their arms hanging, often 34 to 38 in. This plan starts at 37 in, and you can change it under More options." },
            "How high is the counter?" => q with { Answer = "37 in, unless you change it under More options. The feet are cut to reach that height, whatever size your cabinets are." },
            _ => q,
        }),
    ]);

    /// <summary>Each note keeps only the letters this build has; a note left with none is dropped.</summary>
    public static IReadOnlyList<AssemblyNote> Assembly(IReadOnlyList<Part> parts, bool sidesOnBottom = false)
    {
        var present = parts.Where(p => p.Role == PartRole.Cut)
            .Select(p => FileCabinetWorkbenchV1.Letters[p.PartNumber]).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. Notes.Select(n => (Letters: n.Letters.Where(present.Contains).ToList(),
                    Text: sidesOnBottom && n.Letters[0] == "A" ? SidesOnBottom : n.Text))
                .Where(n => n.Letters.Count > 0)
                .Select(n => new AssemblyNote(n.Letters, n.Text)),
        ];
    }
}
