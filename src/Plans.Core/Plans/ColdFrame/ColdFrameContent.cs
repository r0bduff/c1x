using Plans.Core.Engine;
using Plans.Core.Results;

namespace Plans.Core.Plans.ColdFrame;

/// <summary>The cold frame's written content (EP-Cold-Frame/ST-02 Req 6, EP-Plan-Engine/CR-27).</summary>
internal static class ColdFrameContent
{
    public static IReadOnlyList<PlanTool> Tools { get; } = Array.AsReadOnly<PlanTool>(
    [
        new("Circular saw or miter saw that tilts", "Square cuts and the bevels on the joint posts and rafters", ToolNeed.Required,
            "Use the same circular saw with a straight guide for the sloped side boards."),
        new("Jigsaw or circular saw with a straight guide", "Cutting the sloped side boards", ToolNeed.Required),
        new("Block plane", "Trimming a proud edge on the slope", ToolNeed.Helpful),
        new("Utility knife and straightedge, or a fine-tooth blade", "Cutting the roof panels across the ribs", ToolNeed.Required),
        new("Drill and driver with a 1/4\" bit", "Pilot holes, since cedar splits, and the panel holes", ToolNeed.Required,
            "Use one drill and swap between drill bits and a driver bit."),
        new("Speed square and tape measure", "Square cuts and diagonals", ToolNeed.Required),
        new("Level and shovel", "Levelling the spot", ToolNeed.Required),
        new("Angle finder or a phone level", "Checking the slope", ToolNeed.Helpful,
            "Use the level on your phone if it has one."),
    ]);

    public static IReadOnlyList<FinishingNote> Finishing { get; } = Array.AsReadOnly<FinishingNote>(
    [
        new("Look after the cedar", "Let the cedar weather to silver, or oil the outside once a year."),
        new("Keep the soil side bare", "Leave every face that touches soil bare."),
        new("Sun side up", "The panels' UV side always faces the sky."),
    ]);

    public static IReadOnlyList<PlanQuestion> Questions { get; } = Array.AsReadOnly<PlanQuestion>(
    [
        new("What slope does it have, and why?", "Whole boards give 9 to 21 degrees, and 10 to 15 is typical. The back stands whole boards above the front, so nothing is ripped."),
        new("Why corrugated roof panels?", "They're sold at home centres, they're light, and they're used at full width, so nothing is cut along the ribs."),
        new("How much soil does it take?", "See Soil in the plan's summary for the cubic feet to fill the bed at your size."),
        new("What do I do when it gets too hot?", "Prop the lids open on sunny days above about 50 F, or fit an automatic vent opener."),
        new("Can I take the lids off in summer?", "Yes. Take out the hinge screws and lift them off."),
    ]);

    // In build order.
    private static readonly (string[] Letters, string Text)[] Notes =
    [
        (["A", "B"], "The corner posts stand inside the walls, and the wall boards screw into them."),
        (["C", "D"], "A pair of joint posts stands where two lids meet, their tops beveled to the slope to carry a rafter."),
        (["E", "F"], "The front and back walls are whole boards stacked from the ground, so the two lowest courses make the bed and the rest make the frame."),
        (["L"], "On a long wall a short board finishes each course, joined on a joint post."),
        (["G", "H", "J", "K"], "The side boards stack the same way, and the ones above the front are cut on a slant to make the slope for the lids."),
        (["M"], "A rafter lies on each pair of joint posts, under the edges of the two lids that meet there."),
        (["N", "P", "Q"], "Each lid is a flat frame of 2x2s that supports its roof panels at least every 24 in."),
        (["R"], "The roof panels sit on the lid frames with their ribs running down the slope, so water runs off."),
        (["S"], "A pull on the front rail lifts each lid."),
        (["T"], "A notched prop stick holds a lid open on warm days and stores on edge inside the front wall."),
    ];

    /// <summary>Each note keeps only the letters this build has; a note left with none is dropped.</summary>
    public static IReadOnlyList<AssemblyNote> Assembly(IReadOnlyList<Part> parts, IReadOnlyDictionary<string, string> letters)
    {
        var present = parts.Where(p => p.Role == PartRole.Cut).Select(p => letters[p.PartNumber]).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. Notes.Select(n => (Letters: n.Letters.Where(present.Contains).ToList(), n.Text))
                .Where(n => n.Letters.Count > 0)
                .Select(n => new AssemblyNote(n.Letters, n.Text)),
        ];
    }
}
