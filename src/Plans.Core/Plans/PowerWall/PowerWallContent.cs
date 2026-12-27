using Plans.Core.Engine;
using Plans.Core.Results;

namespace Plans.Core.Plans.PowerWall;

/// <summary>The words the plan and build pages show (ST-02 Req 9, EP-Plan-Engine/CR-27). Draft wording.</summary>
internal static class PowerWallContent
{
    public static IReadOnlyList<PlanTool> Tools { get; } = Array.AsReadOnly<PlanTool>(
    [
        new("Circular saw or table saw", "Cut the sheet into strips and parts, and rip the cleat bevel.", ToolNeed.Required,
            "Have the store cut the strips; you still need a saw to cut the parts to length and rip the 45 degree cleats."),
        new("Jigsaw", "Cut the slots open.", ToolNeed.Required, "Borrow one for an afternoon."),
        new("Drill and driver", "Drill the holes and drive every screw.", ToolNeed.Required),
        new("1 1/2 in hole saw or Forstner bit", "Drill each slot's round end and the cord hole.", ToolNeed.Required,
            "A spade bit works too, with scrap clamped underneath."),
        new("Measure and mark", "Tape measure, square, straight edge and a pencil for the slots and shelf lines.", ToolNeed.Required),
        new("Clamps", "Hold the saw guide, the scrap under the slots and the box while the glue sets.", ToolNeed.Required),
        new("Level", "Set the wall cleat level.", ToolNeed.Required, "A phone level works on a short rack."),
        new("Stud finder", "Find the studs for the wall cleat.", ToolNeed.Required,
            "A strong magnet finds the drywall screws in the studs."),
        new("Safety", "Safety glasses and hearing protection for every cut.", ToolNeed.Required),
    ]);

    public static IReadOnlyList<FinishingNote> Finishing { get; } = Array.AsReadOnly<FinishingNote>(
    [
        new("Leave it bare.", "It's a shop rack, and it works as it is."),
        new("Smooth the edges.", "Sand the slots and front edges so hands and cords don't catch on splinters."),
        new("Painting or sealing?", "Do it before you hang the rack, and keep paint off the two cleat bevels so they seat fully."),
    ]);

    public static IReadOnlyList<PlanQuestion> Questions { get; } = Array.AsReadOnly<PlanQuestion>(
    [
        new("Which tools fit?", "Handles up to 1 1/4 in wide and battery feet at least 2 1/2 in wide. Measure yours, and give each tool more space if the heads are bulky. From 4 tools up, the right-hand slot is cut 2 1/2 in wide, so a jigsaw can hang there by its battery."),
        new("Can I hang it on drywall alone?", "No. The wall cleat screws into wood studs, two or more on most racks. Drywall anchors alone will not hold a loaded rack."),
        new("My studs don't match the plan. What now?", "Change the stud spacing or the first stud under More options before you cut, so every screw lands in a stud."),
        new("Will it work on a concrete or block wall?", "Not with this plan. It is drawn for wood studs only."),
        new("How do the chargers get power?", "Plug them into a power strip and run its cord out through the hole in the left side. The strip isn't on the shopping list."),
        new("Can it be wider than 4 ft?", "Yes, as long as it fits an 8 ft sheet. Past 4 ft the sheet is cut along its length instead of across."),
    ]);

    public static IReadOnlyList<GlanceFact> Glance(int hanging) =>
    [
        new("skill", "Beginner+", "New skill: hanging on a French cleat"),
        new("people", "2 to hang it", $"A second pair of hands for step {hanging}."),
    ];

    public static IReadOnlyList<AssemblyNote> Assembly { get; } = Array.AsReadOnly<AssemblyNote>(
    [
        new(["A"], "Holds the tools, one to a slot."),
        new(["B"], "Holds the bit cases."),
        new(["C"], "Squares the rack and takes the screws for the cleat and the spacer."),
        new(["D"], "Has the cord hole for the chargers."),
        new(["E"], "Mirrors the left, without the hole."),
        new(["F"], "Tilts toward you, so packs are easy to grab."),
        new(["G"], "One goes on the rack and one on the studs, and their slopes lock together."),
        new(["H"], "Keeps the rack straight on the wall."),
        new(["J"], "Stops chargers and packs sliding off their shelf."),
    ]);
}
