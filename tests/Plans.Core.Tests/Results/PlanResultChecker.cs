using System.Text.RegularExpressions;
using Plans.Core.Units;
using Plans.Core.Engine;
using Plans.Core.Reference;

// The namespace of the results it checks, so a test that reads results already sees it.
namespace Plans.Core.Results;

/// <summary>The consistency rule a <see cref="ResultProblem"/> breaks (ST-03 Req 2, with CR-A/B/C).</summary>
public enum CheckRule
{
    /// <summary>2.1 Part ids are unique.</summary>
    UniquePartIds,

    /// <summary>2.2 All three blank dimensions are &gt; 0.</summary>
    PositiveDimensions,

    /// <summary>
    /// 2.3 Parts sharing a part number are identical (stock, dimensions, role, and cuts as given or
    /// after a half turn of the blank, CR-29), and parts with different numbers differ. Grouped reference parts are compared group by group (CR-B).
    /// </summary>
    PartNumberIdentity,

    /// <summary>2.4 Every part's step exists; every step's part numbers exist; steps are numbered 1…n.</summary>
    StepReferences,

    /// <summary>2.5 Every cut lies within its blank's face (slot detail per CR-C).</summary>
    CutsWithinFace,

    /// <summary>2.6 No part goes below the floor, Y = 0 (every part per CR-C; turned parts per CR-A).</summary>
    AboveFloor,

    /// <summary>2.7 (CR-C) Steps, parts and hardware agree with each other.</summary>
    StepCrossCheck,

    /// <summary>(CR-B, CR-30) <c>Group</c> only on reference and hardware parts; one group shares role, part number, stock and step.</summary>
    GroupConsistency,

    /// <summary>(CR-C) Container hints only on a container standing upright (thickness along Y).</summary>
    ContainerHintsUpright,

    /// <summary>(CR-21) Steps with phases and words: phases consecutive, text within its limits, people 1 or 2, worked-on parts exist.</summary>
    StepText,

    /// <summary>(CR-23) A cut part from a sheet stock has the sheet's real thickness and fits on one sheet, either way round.</summary>
    SheetFit,

    /// <summary>(CR-31) Movement ids are unique, pivots and slides are valid, and parts reference declared movement ids.</summary>
    Movement,

    /// <summary>(CR-30) Shape, look and step fit the part's role.</summary>
    RoleRules,

    /// <summary>(CR-43) Two cut parts may touch but not take up the same space.</summary>
    Overlap,
}

/// <summary>One thing wrong with a <see cref="PlanResult"/>.</summary>
public sealed record ResultProblem(CheckRule Rule, string Message);

/// <summary>
/// Checks that a <see cref="PlanResult"/> is internally consistent (ST-03 Req 2). Plan tests call
/// it; it is not run in production. Returns an empty list when the result is valid.
/// </summary>
public static class PlanResultChecker
{
    /// <summary>
    /// How far below Y = 0 a <em>turned</em> part's lowest point may compute and still count as on
    /// the floor. Turned positions go through a square root, so a corner that is exactly on the
    /// floor can come out a few 1e-27" either side; 1e-20" matches the paper test's tolerance (M14)
    /// and is far below anything measurable. Parts that aren't turned are checked exactly.
    /// </summary>
    public const decimal FloorTolerance = 1e-20m;

    /// <summary>
    /// Checks the generated result. Supply its plan identity to check the default view and wall-hung wording.
    /// <paramref name="meantToOverlap"/> is the pairs of part ids a plan's test allows to share space (CR-43 Req 3).
    /// </summary>
    public static IReadOnlyList<ResultProblem> Check(
        PlanResult result, ReferenceValues? reference = null, PlanIdentity? identity = null,
        IReadOnlyCollection<(string, string)>? meantToOverlap = null)
    {
        ArgumentNullException.ThrowIfNull(result);

        var problems = new List<ResultProblem>();
        CheckUniqueIds(result, problems);                                 // 2.1
        CheckDimensions(result, problems);                                // 2.2
        var inconsistentGroups = CheckGroups(result, problems);           // CR-B
        CheckIdentity(result, inconsistentGroups, problems);              // 2.3
        CheckStepReferences(result, problems);                            // 2.4
        CheckCuts(result, problems);                                      // 2.5
        CheckFloor(result, problems);                                     // 2.6
        CheckCrossReferences(result, problems);                           // 2.7
        CheckContainerHints(result, problems);                            // CR-C
        CheckStepText(result, identity, problems);                                  // CR-21
        if (identity is { WallHung: true })
            CheckWallHungText(result, identity, problems);                // CR-32
        CheckSheetFit(result, reference, problems);                       // CR-23
        CheckMovement(result, problems);                                  // CR-31
        CheckRoles(result, reference, problems);                          // CR-30
        CheckOverlaps(result, meantToOverlap ?? [], problems);            // CR-43
        return problems.AsReadOnly();
    }

    private static void CheckOverlaps(
        PlanResult result, IReadOnlyCollection<(string, string)> allowed, List<ResultProblem> problems)
    {
        var cuts = result.Parts.Where(p => p.Role == PartRole.Cut)
            .Select(p => (p.Id, Solid: new PartOverlap.Solid(p))).ToList();
        for (var i = 0; i < cuts.Count; i++)
        {
            for (var j = i + 1; j < cuts.Count; j++)
            {
                if (PartOverlap.Between(cuts[i].Solid, cuts[j].Solid)
                    && !allowed.Contains((cuts[i].Id, cuts[j].Id)) && !allowed.Contains((cuts[j].Id, cuts[i].Id)))
                {
                    problems.Add(new(CheckRule.Overlap, $"Parts '{cuts[i].Id}' and '{cuts[j].Id}' overlap."));
                }
            }
        }
    }

    private static void CheckRoles(PlanResult result, ReferenceValues? reference, List<ResultProblem> problems)
    {
        foreach (var part in result.Parts)
        {
            if (part.Role == PartRole.Cut && part.Shape == PartShape.Cylinder)
                Add(part, "is a cut part, so it can't be a cylinder");
            if (part.Appearance is Appearance.Metal or Appearance.BrightMetal && part.Role is not (PartRole.Reference or PartRole.Hardware))
                Add(part, "has a metal look that requires a reference or hardware part");
            if (part.Appearance is Appearance.Mdf or Appearance.Laminate
                && !(part.Role == PartRole.Cut && reference is not null
                     && reference.Stock.TryGetValue(part.Stock, out var sheet) && sheet.Kind == StockKind.Sheet))
                Add(part, "has an MDF or laminate look that requires a cut sheet part");

            if ((part.Shape == PartShape.Tool || part.Tool is not null) && part.Role != PartRole.Reference)
                Add(part, "uses a tool, which requires the reference role");

            if (part.Shape == PartShape.Tool)
            {
                if (part.Appearance != Appearance.ReferenceBody)
                    Add(part, "is a tool, which requires the reference-body look");

                var facing = part.Facing ?? ToolFacing.PositiveZ;
                var validFacing = Enum.IsDefined(facing);
                if (!validFacing)
                    Add(part, "has an invalid tool facing");

                if (part.Tool is not { } id || reference is null || !reference.Tools.TryGetValue(id, out var spec))
                    Add(part, $"has an unknown tool id '{part.Tool}'");
                else if (validFacing && !MatchesFootprint((part with { Rotation = null }).Size, spec.SizeFor(facing)))
                    Add(part, "has a blank that differs from the turned tool footprint");
            }
            else if (part.Tool is not null || part.Facing is not null)
                Add(part, "has tool or facing fields on a non-tool shape");
            if (part.Appearance == Appearance.Wall && part.Role != PartRole.Context)
                Add(part, "looks like wall but isn't a context part");
            // Without the reference data the stock can't be shown to be glazing, so that fails too.
            if (part.Appearance == Appearance.Clear
                && !(part.Role == PartRole.Cut && reference is not null
                     && reference.Stock.TryGetValue(part.Stock, out var stock) && stock.Glazing))
                Add(part, "is clear, which only a cut part on a glazing stock can be");
            if (part.Role is PartRole.Cut or PartRole.Reference && part.Step is null)
                Add(part, "has no step");
            if (part.Role == PartRole.Context && part.Step is not null)
                Add(part, "is a context part, so it can't have a step");
        }

        static bool MatchesFootprint(Vec3 actual, Vec3 expected) =>
            Math.Abs(actual.X - expected.X) <= 0.001m
            && Math.Abs(actual.Y - expected.Y) <= 0.001m
            && Math.Abs(actual.Z - expected.Z) <= 0.001m;

        void Add(Part part, string why) => problems.Add(new(CheckRule.RoleRules, $"Part '{part.Id}' {why}."));
    }

    private static void CheckMovement(PlanResult result, List<ResultProblem> problems)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);

        foreach (var pivot in result.Pivots)
        {
            CheckDeclaration("Pivot", pivot.Id, pivot.Axis);
            if (pivot.OpenAngle is < -180 or 0 or > 180)
                problems.Add(new(CheckRule.Movement, $"Pivot '{pivot.Id}' must have a nonzero open angle between -180 and 180 degrees."));
        }

        foreach (var slide in result.Slides)
        {
            CheckDeclaration("Slide", slide.Id, slide.Axis);
            if (slide.OpenDistance == 0)
                problems.Add(new(CheckRule.Movement, $"Slide '{slide.Id}' must have a nonzero open distance."));
        }

        foreach (var part in result.Parts)
        {
            if (part.MovesWith is { } id && !ids.Contains(id))
                problems.Add(new(CheckRule.Movement, $"Part '{part.Id}' moves with '{id}', which is not a declared pivot or slide."));
        }

        void CheckDeclaration(string kind, string id, Axis axis)
        {
            if (!ids.Add(id))
                problems.Add(new(CheckRule.Movement, $"{kind} '{id}' reuses a movement id."));
            if (!Enum.IsDefined(axis))
                problems.Add(new(CheckRule.Movement, $"{kind} '{id}' must use the x, y or z axis."));
        }
    }

    // ---- 2.1 ----------------------------------------------------------------------------------

    private static void CheckUniqueIds(PlanResult result, List<ResultProblem> problems)
    {
        foreach (var duplicate in result.Parts.GroupBy(p => p.Id, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            problems.Add(new(CheckRule.UniquePartIds, $"Part id '{duplicate.Key}' is used by {duplicate.Count()} parts."));
        }
    }

    // ---- 2.2 ----------------------------------------------------------------------------------

    private static void CheckDimensions(PlanResult result, List<ResultProblem> problems)
    {
        foreach (var part in result.Parts.Where(p => p.Length <= 0m || p.Width <= 0m || p.Thickness <= 0m))
        {
            problems.Add(new(CheckRule.PositiveDimensions,
                $"Part '{part.Id}' is {part.Length} × {part.Width} × {part.Thickness}; every dimension must be greater than 0."));
        }
    }

    // ---- CR-B: groups -------------------------------------------------------------------------

    /// <summary>Reports broken groups and returns their ids, so rule 2.3 can leave them out instead of reporting them twice.</summary>
    private static HashSet<string> CheckGroups(PlanResult result, List<ResultProblem> problems)
    {
        var inconsistent = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in result.Parts.Where(p => p.Group is not null).GroupBy(p => p.Group!, StringComparer.Ordinal))
        {
            var members = group.ToList();
            var first = members[0];
            if (members.Any(p => p.Role is PartRole.Cut or PartRole.Context))
            {
                problems.Add(new(CheckRule.GroupConsistency,
                    $"Group '{group.Key}' contains a cut or context part; only reference and hardware parts can be grouped."));
                inconsistent.Add(group.Key);
            }
            else if (members.Any(p => p.Role != first.Role
                                   || !string.Equals(p.PartNumber, first.PartNumber, StringComparison.Ordinal)
                                   || !string.Equals(p.Stock, first.Stock, StringComparison.Ordinal)
                                   || p.Step != first.Step))
            {
                problems.Add(new(CheckRule.GroupConsistency,
                    $"The parts of group '{group.Key}' must share one role, part number, stock and step."));
                inconsistent.Add(group.Key);
            }
        }

        return inconsistent;
    }

    // ---- 2.3 ----------------------------------------------------------------------------------

    /// <summary>
    /// What a part number stands for: one ungrouped part, or one reference group's boxes in
    /// output order (CR-B). Two units are the same thing when every box matches.
    /// </summary>
    private sealed record NumberedUnit(string PartNumber, string Label, bool IsGroup, IReadOnlyList<Part> Boxes);

    private static void CheckIdentity(PlanResult result, HashSet<string> inconsistentGroups, List<ResultProblem> problems)
    {
        var units = new List<NumberedUnit>();
        var seenGroups = new HashSet<string>(StringComparer.Ordinal);
        foreach (var part in result.Parts)
        {
            if (part.Group is null)
            {
                units.Add(new(part.PartNumber, $"part '{part.Id}'", false, [part]));
            }
            else if (!inconsistentGroups.Contains(part.Group) && seenGroups.Add(part.Group))
            {
                var boxes = result.Parts.Where(p => string.Equals(p.Group, part.Group, StringComparison.Ordinal)).ToList();
                units.Add(new(part.PartNumber, $"group '{part.Group}'", true, boxes));
            }
        }

        var byNumber = units.GroupBy(u => u.PartNumber, StringComparer.Ordinal).ToList();

        // Parts sharing a number are identical.
        foreach (var number in byNumber)
        {
            var first = number.First();
            var different = number.Skip(1).FirstOrDefault(u => !SameThing(first, u));
            if (different is not null)
            {
                problems.Add(new(CheckRule.PartNumberIdentity,
                    $"{first.Label} and {different.Label} share part number '{number.Key}' but differ in stock, dimensions, role or cuts."));
            }
        }

        // Parts with different numbers differ.
        for (var i = 0; i < byNumber.Count; i++)
        {
            for (var j = i + 1; j < byNumber.Count; j++)
            {
                if (SameThing(byNumber[i].First(), byNumber[j].First()))
                {
                    problems.Add(new(CheckRule.PartNumberIdentity,
                        $"Part numbers '{byNumber[i].Key}' and '{byNumber[j].Key}' are identical parts; they should share one number."));
                }
            }
        }
    }

    private static bool SameThing(NumberedUnit a, NumberedUnit b) =>
        a.IsGroup == b.IsGroup
        && a.Boxes.Count == b.Boxes.Count
        && a.Boxes.Zip(b.Boxes).All(pair => SameBlank(pair.First, pair.Second));

    /// <summary>Identity for numbering (PE-D7): stock, role, the three dimensions and the cuts. Not placement (Min, Orientation, Rotation).</summary>
    private static bool SameBlank(Part a, Part b) =>
        string.Equals(a.Stock, b.Stock, StringComparison.Ordinal)
        && string.Equals(a.Tool, b.Tool, StringComparison.Ordinal)
        && (a.Facing ?? ToolFacing.PositiveZ) == (b.Facing ?? ToolFacing.PositiveZ)
        && a.Role == b.Role
        && a.Shape == b.Shape
        && a.Length == b.Length
        && a.Width == b.Width
        && a.Thickness == b.Thickness
        && HalfTurns.Any(turn => SameCuts(Turned(a, turn), Turned(b, default)));

    /// <summary>
    /// The blank as given, and half-turned about its thickness axis (both flip), or its length or
    /// width axis (one flips and the faces swap). Length may run along u or v; the set is the same.
    /// </summary>
    private static readonly (bool U, bool V, bool Face)[] HalfTurns =
        [(false, false, false), (true, true, false), (false, true, true), (true, false, true)];

    /// <summary>A part's cuts after a half turn, reduced to what identity compares: geometry, not how an angle was written.</summary>
    private static List<Cut> Turned(Part part, (bool U, bool V, bool Face) turn)
    {
        var (faceU, faceV) = part.FaceSize;

        SlotEdge Edge(SlotEdge edge) => edge switch
        {
            SlotEdge.UMin when turn.U => SlotEdge.UMax,
            SlotEdge.UMax when turn.U => SlotEdge.UMin,
            SlotEdge.VMin when turn.V => SlotEdge.VMax,
            SlotEdge.VMax when turn.V => SlotEdge.VMin,
            _ => edge,
        };

        ClipCorner Corner(ClipCorner corner)
        {
            var uMax = corner is ClipCorner.UMaxVMin or ClipCorner.UMaxVMax ^ turn.U;
            var vMax = corner is ClipCorner.UMinVMax or ClipCorner.UMaxVMax ^ turn.V;
            return uMax
                ? vMax ? ClipCorner.UMaxVMax : ClipCorner.UMaxVMin
                : vMax ? ClipCorner.UMinVMax : ClipCorner.UMinVMin;
        }

        LongFace Face(LongFace face) =>
            !turn.Face ? face : face == LongFace.Front ? LongFace.Back : LongFace.Front;

        return [.. part.Cuts.Select(cut => cut switch
        {
            Hole h => new Hole(turn.U ? faceU - h.U : h.U, turn.V ? faceV - h.V : h.V, h.Diameter),
            // A slot's centre is measured along its edge: v on a U edge, u on a V edge.
            Slot s => s with
            {
                Edge = Edge(s.Edge),
                Center = s.Edge is SlotEdge.UMin or SlotEdge.UMax
                    ? (turn.V ? faceV - s.Center : s.Center)
                    : (turn.U ? faceU - s.Center : s.Center),
            },
            Clip c => new Clip(Corner(c.Corner), c.DU, c.DV),
            Bevel b => new Bevel(Edge(b.Edge), Slope.FromRiseRun(b.Slope.Rise / b.Slope.Run, 1m), Face(b.LongFace)),
            _ => (Cut)cut,
        })];
    }

    /// <summary>
    /// The same cuts, in any order, compared value by value. (A record's own Equals would compare
    /// the two lists by reference, so it can't be used here.)
    /// </summary>
    private static bool SameCuts(IReadOnlyList<Cut> a, IReadOnlyList<Cut> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        var unmatched = b.ToList();
        foreach (var cut in a)
        {
            var index = unmatched.IndexOf(cut);
            if (index < 0)
            {
                return false;
            }

            unmatched.RemoveAt(index);
        }

        return true;
    }

    // ---- 2.4 ----------------------------------------------------------------------------------

    private static void CheckStepReferences(PlanResult result, List<ResultProblem> problems)
    {
        var numbers = result.Steps.Select(s => s.Number).ToList();
        if (!numbers.SequenceEqual(Enumerable.Range(1, numbers.Count)))
        {
            problems.Add(new(CheckRule.StepReferences,
                $"Steps must be numbered 1…{numbers.Count} in order; they are numbered {string.Join(", ", numbers)}."));
        }

        var stepNumbers = numbers.ToHashSet();
        foreach (var part in result.Parts.Where(p => p.Step is { } number && !stepNumbers.Contains(number)))
        {
            problems.Add(new(CheckRule.StepReferences, $"Part '{part.Id}' is installed in step {part.Step}, which doesn't exist."));
        }

        var partNumbers = result.Parts.Select(p => p.PartNumber).ToHashSet(StringComparer.Ordinal);
        foreach (var step in result.Steps)
        {
            foreach (var number in step.PartNumbers.Distinct(StringComparer.Ordinal).Where(n => !partNumbers.Contains(n)))
            {
                problems.Add(new(CheckRule.StepReferences, $"Step {step.Number} lists part number '{number}', which no part has."));
            }
        }
    }

    // ---- 2.5 ----------------------------------------------------------------------------------

    private static void CheckCuts(PlanResult result, List<ResultProblem> problems)
    {
        foreach (var part in result.Parts)
        {
            var (faceU, faceV) = part.FaceSize;
            foreach (var cut in part.Cuts)
            {
                if (part.Rotation is { About: not PartDimension.Thickness } && cut is not (Clip or Bevel))
                {
                    problems.Add(new(CheckRule.CutsWithinFace, $"Part '{part.Id}' can only have clips and bevels when turned about length or width."));
                    continue;
                }

                var why = cut switch
                {
                    Hole hole => HoleProblem(hole, faceU, faceV),
                    Slot slot => SlotProblem(slot, faceU, faceV),
                    Clip clip => ClipProblem(clip, faceU, faceV),
                    Bevel bevel => BevelProblem(bevel),
                    _ => "is not a known cut type",
                };
                if (why is not null)
                {
                    problems.Add(new(CheckRule.CutsWithinFace, $"Part '{part.Id}' ({faceU} × {faceV} face): {cut} {why}."));
                }
            }

            CheckBevels(part, problems);
        }
    }

    /// <summary>tan 0.5° to 6 places, as <see cref="Slope.FromDegrees"/> gives it.</summary>
    private const decimal MinBevelSlope = 0.008727m;

    private const decimal MinBevelFace = 0.125m;

    private static string? BevelProblem(Bevel bevel) =>
        bevel.Slope.Rise < MinBevelSlope * bevel.Slope.Run || bevel.Slope.Rise > bevel.Slope.Run
            ? "is outside 1/2 to 45 degrees"
            : null;

    /// <summary>CR-29 Req 3 and 4: how many bevels, the face they leave, and clips that share their corners.</summary>
    private static void CheckBevels(Part part, List<ResultProblem> problems)
    {
        var bevels = part.Cuts.OfType<Bevel>().ToList();
        if (bevels.Count == 0)
        {
            return;
        }

        void Add(string why) => problems.Add(new(CheckRule.CutsWithinFace, $"Part '{part.Id}' {why}."));

        if (bevels.Count > 2)
        {
            Add("has more than two bevels");
        }

        if (bevels.GroupBy(b => b.Edge).Any(g => g.Count() > 1))
        {
            Add("has two bevels on one edge");
            return;
        }

        // A bad slope is already reported, and the face it would leave means nothing.
        if (bevels.Any(b => BevelProblem(b) is not null))
        {
            return;
        }

        var (faceU, faceV) = part.FaceSize;
        decimal Inset(Bevel b) => part.Thickness * b.Slope.Rise / b.Slope.Run;

        // Each bevel narrows the face opposite its long one, so bevels on opposite edges can narrow the same face.
        foreach (var face in bevels.GroupBy(b => (UEdge: b.Edge is SlotEdge.UMin or SlotEdge.UMax, b.LongFace)))
        {
            var left = (face.Key.UEdge ? faceU : faceV) - face.Sum(Inset);
            if (left < MinBevelFace)
            {
                Add($"is left with {left:0.####} of face across its bevel; at least 1/8 is needed");
            }
        }

        foreach (var clip in part.Cuts.OfType<Clip>())
        {
            var uMax = clip.Corner is ClipCorner.UMaxVMin or ClipCorner.UMaxVMax;
            var vMax = clip.Corner is ClipCorner.UMinVMax or ClipCorner.UMaxVMax;
            foreach (var bevel in bevels)
            {
                // Only a clip at one of the beveled edge's corners: its cut across that edge must fit the face left.
                var tooFar = bevel.Edge switch
                {
                    SlotEdge.UMin => !uMax && clip.DU > faceU - Inset(bevel),
                    SlotEdge.UMax => uMax && clip.DU > faceU - Inset(bevel),
                    SlotEdge.VMin => !vMax && clip.DV > faceV - Inset(bevel),
                    _ => vMax && clip.DV > faceV - Inset(bevel),
                };
                if (tooFar)
                {
                    Add($"has a clip at {clip.Corner} that runs past the face left by the bevel on {bevel.Edge}");
                }
            }
        }
    }

    private static string? HoleProblem(Hole hole, decimal faceU, decimal faceV)
    {
        if (hole.Diameter <= 0m)
        {
            return "has no diameter";
        }

        var r = hole.Diameter / 2m;
        return hole.U - r < 0m || hole.U + r > faceU || hole.V - r < 0m || hole.V + r > faceV
            ? "reaches outside the face"
            : null;
    }

    /// <summary>
    /// CR-C: <c>Center ± Width/2</c> within the edge; <c>Width/2 ≤ Length ≤</c> the face size across
    /// the edge (the round end has radius Width/2, so this keeps it inside the face).
    /// </summary>
    private static string? SlotProblem(Slot slot, decimal faceU, decimal faceV)
    {
        var opensFromAUEdge = slot.Edge is SlotEdge.UMin or SlotEdge.UMax;
        var alongEdge = opensFromAUEdge ? faceV : faceU;
        var acrossEdge = opensFromAUEdge ? faceU : faceV;
        var halfWidth = slot.Width / 2m;

        if (slot.Width <= 0m)
        {
            return "has no width";
        }

        if (slot.Center - halfWidth < 0m || slot.Center + halfWidth > alongEdge)
        {
            return $"runs past the end of its {alongEdge} edge";
        }

        if (slot.Length < halfWidth)
        {
            return "is shorter than its own round end";
        }

        return slot.Length > acrossEdge ? $"is longer than the {acrossEdge} face across its edge" : null;
    }

    private static string? ClipProblem(Clip clip, decimal faceU, decimal faceV)
    {
        if (clip.DU < 0m || clip.DV < 0m)
        {
            return "has a negative distance, so it points outside the face";
        }

        if (clip.DU == 0m || clip.DV == 0m)
        {
            return "cuts nothing (both distances must be greater than 0)";
        }

        return clip.DU > faceU || clip.DV > faceV ? "is larger than the face" : null;
    }

    // ---- 2.6 ----------------------------------------------------------------------------------

    private static void CheckFloor(PlanResult result, List<ResultProblem> problems)
    {
        foreach (var part in result.Parts)
        {
            var lowest = LowestY(part);
            var limit = part.Rotation is null ? 0m : -FloorTolerance;
            if (lowest < limit)
            {
                problems.Add(new(CheckRule.AboveFloor, $"Part '{part.Id}' reaches Y = {lowest}, below the floor (Y = 0)."));
            }
        }
    }

    /// <summary>
    /// The lowest world Y of the turned outline, or <c>Min.Y</c> if the turn leaves Y fixed.
    /// </summary>
    private static decimal LowestY(Part part)
    {
        if (part.Rotation is not { } rotation || part.Orientation.AxisOf(rotation.About) == Axis.Y)
        {
            // A part turned about Y stays level: its whole outline is at Min.Y.
            return part.Min.Y;
        }

        var yIsU = rotation.Plane(part.Orientation).U == Axis.Y;
        return FinishedOutline.TurnedPoints(part, rotation).Min(point => yIsU ? point.U : point.V);
    }

    // ---- 2.7 (CR-C) ---------------------------------------------------------------------------

    private static void CheckCrossReferences(PlanResult result, List<ResultProblem> problems)
    {
        // Steps are looked up by number; if two share a number (already a 2.4 problem) their lists are pooled.
        var listedByStep = result.Steps
            .GroupBy(s => s.Number)
            .ToDictionary(g => g.Key, g => g.SelectMany(s => s.PartNumbers).ToHashSet(StringComparer.Ordinal));

        var placed = result.Parts.Where(p => p.Step is not null).Select(p => (p.PartNumber, Step: p.Step!.Value)).Distinct().ToList();
        foreach (var (number, step) in placed)
        {
            // A missing step is already a 2.4 problem.
            if (listedByStep.TryGetValue(step, out var listed) && !listed.Contains(number))
            {
                problems.Add(new(CheckRule.StepCrossCheck, $"Step {step} installs part number '{number}' but doesn't list it."));
            }
        }

        var partNumbers = result.Parts.Select(p => p.PartNumber).ToHashSet(StringComparer.Ordinal);
        var placedSet = placed.ToHashSet();
        foreach (var step in result.Steps)
        {
            // A number no part has is already a 2.4 problem.
            foreach (var number in step.PartNumbers.Distinct(StringComparer.Ordinal)
                         .Where(n => partNumbers.Contains(n) && !placedSet.Contains((n, step.Number))))
            {
                problems.Add(new(CheckRule.StepCrossCheck, $"Step {step.Number} lists part number '{number}' but no '{number}' part is installed in it."));
            }
        }

        var hardwareCodes = result.Hardware.Select(h => h.Code).ToHashSet(StringComparer.Ordinal);
        foreach (var step in result.Steps)
        {
            foreach (var code in step.HardwareCodes.Distinct(StringComparer.Ordinal).Where(c => !hardwareCodes.Contains(c)))
            {
                problems.Add(new(CheckRule.StepCrossCheck, $"Step {step.Number} uses hardware '{code}', which isn't in the hardware list."));
            }
        }
    }

    // ---- CR-23: sheet fit ---------------------------------------------------------------------

    private static void CheckSheetFit(PlanResult result, ReferenceValues? reference, List<ResultProblem> problems)
    {
        if (reference is null)
        {
            return;
        }

        foreach (var part in result.Parts.Where(p => p.Role == PartRole.Cut))
        {
            if (!reference.Stock.TryGetValue(part.Stock, out var sheet) || sheet.Kind != StockKind.Sheet)
            {
                continue;
            }

            // PW-D53: 23/32" plywood may count as the 3/4" it is sold as.
            if (part.Thickness != sheet.ActualThickness && part.Thickness != Math.Ceiling(sheet.ActualThickness * 8m) / 8m)
            {
                problems.Add(new(CheckRule.SheetFit,
                    $"Part '{part.Id}' is {part.Thickness} thick but {sheet.DisplayName} is {sheet.ActualThickness}."));
            }

            // Either way round (grain isn't tracked, CR-23 Req 6): short side to the sheet's short side, long to long.
            var (small, large) = (Math.Min(part.Length, part.Width), Math.Max(part.Length, part.Width));
            var sheetLength = sheet.LengthsAvailable.DefaultIfEmpty(0m).Max();
            if (small > Math.Min(sheet.ActualWidth, sheetLength) || large > Math.Max(sheet.ActualWidth, sheetLength))
            {
                problems.Add(new(CheckRule.SheetFit,
                    $"Part '{part.Id}' is {part.Length} × {part.Width}, too big for one {sheet.DisplayName} sheet."));
            }
        }
    }

    // ---- CR-C: container hints ----------------------------------------------------------------

    private static void CheckContainerHints(PlanResult result, List<ResultProblem> problems)
    {
        foreach (var part in result.Parts.Where(p => p.ContainerHints is not null
            && (p.Orientation.ThicknessAxis != Axis.Y || p.Rotation is not null)))
        {
            problems.Add(new(CheckRule.ContainerHintsUpright,
                $"Part '{part.Id}' has container hints and must stand upright without a turn."));
        }
    }

    // ---- CR-21: step phases and words ---------------------------------------------------------

    // Match a quantity attached to the screws, not the number of studs or a screw dimension.
    // The count can precede a size ("two 1/4 x 3 1/2" ...") or follow the screws ("2 per stud").
    private const string Quantity = @"(?<![\w#./-])(?:[1-9]\d*|one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve)\s+";
    private static readonly Regex ScrewCount = new(
        $$"""
        {{Quantity}}
        (?:\#\d+\s+|\d+/\d+"?\s*x\s*)?       # gauge or diameter
        (?:x\s*)?
        (?:\d+(?:[ -]\d+/\d+|\.\d+)?[ -]*(?:"|in(?:ch(?:es)?)?\.?)\s+)?  # length
        (?:(?!(?:studs?|holes?|in(?:ch(?:es)?)?)\b)[a-z-]+\s+){0,3}screws?\b
        |
        \bscrews?\b
        (?:\s+into\s+(?:each\s+of\s+)?(?:(?:the|each)\s+)?(?:{{Quantity}})?studs?(?=\s*[,(-]))?
        [\s,:(-]+{{Quantity}}(?:per\s+stud|in\s+all|total)\b
        """,
        RegexOptions.IgnorePatternWhitespace | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex StudWord = new(@"\bstuds?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Weight = new(@"\d[\s-]*(?:lbs?|pounds?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static void CheckWallHungText(PlanResult result, PlanIdentity identity, List<ResultProblem> problems)
    {
        void RejectWeight(string field, string? text)
        {
            if (text is not null && Weight.IsMatch(text))
                problems.Add(new(CheckRule.StepText, $"{field} must not state a weight for a wall-hung plan."));
        }

        var anchors = result.Steps.Where(step => step.Anchor).ToList();
        if (anchors.Count == 0)
        {
            problems.Add(new(CheckRule.StepText, "A wall-hung plan must have at least one anchoring step (anchor: true)."));
        }
        else if (!anchors.Any(step => step.Caption is { } caption && ScrewCount.IsMatch(caption) && StudWord.IsMatch(caption)))
        {
            foreach (var step in anchors)
            {
                var caption = step.Caption ?? "";
                if (!ScrewCount.IsMatch(caption))
                    problems.Add(new(CheckRule.StepText, $"Step {step.Number}: anchoring caption is missing a screw count."));
                if (!StudWord.IsMatch(caption))
                    problems.Add(new(CheckRule.StepText, $"Step {step.Number}: anchoring caption must say the screws go into studs."));
            }
        }

        RejectWeight("Plan summary", identity.Summary);
        foreach (var step in result.Steps)
        {
            RejectWeight($"Step {step.Number} caption", step.Caption);
            RejectWeight($"Step {step.Number} caution", step.Caution);
        }

        foreach (var summary in result.Summary)
        {
            var field = $"Summary '{summary.Key}'";
            RejectWeight(field, summary.Label);
            if (summary is TableSummaryValue table)
            {
                foreach (var column in table.Columns)
                    RejectWeight(field, column);
                foreach (var cell in table.Rows.SelectMany(row => row).OfType<TextCell>())
                    RejectWeight(field, cell.Text);
            }
        }
    }

    private const int MaxCaption = 300;
    private const int MaxCheckOrCaution = 200;

    /// <summary>
    /// PE-D40: when one step describes its picture, all do; each only moves parts the build has, once each, and what
    /// it measures is as long as it says.
    /// </summary>
    private static void CheckPictures(PlanResult result, List<ResultProblem> problems)
    {
        if (result.Steps.All(s => s.Picture is null))
            return;

        var ids = result.Parts.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var props = new Dictionary<string, Part>(StringComparer.Ordinal);
        foreach (var step in result.Steps)
        {
            void Add(string what) => problems.Add(new(CheckRule.StepText, $"Step {step.Number}: {what}."));
            if (step.Picture is not { } picture)
            {
                Add("has no picture");
                continue;
            }

            var moved = picture.Moves.SelectMany(m => m.PartIds).ToList();
            if (moved.FirstOrDefault(id => !ids.Contains(id)) is { } unknown)
                Add($"picture moves unknown part '{unknown}'");
            if (moved.Count != moved.Distinct(StringComparer.Ordinal).Count())
                Add("picture moves a part twice");
            if (picture.Hides.FirstOrDefault(id => !ids.Contains(id) || moved.Contains(id)) is { } wrong)
                Add($"picture hides '{wrong}', which isn't a part or is moved too");
            if (picture.Props.Any(p => ids.Contains(p.Id)))
                Add("picture reuses a part's id");
            // The drawing has one of each id for the whole build.
            foreach (var prop in picture.Props)
                if (props.TryAdd(prop.Id, prop) is false && (props[prop.Id].Min, props[prop.Id].Size, props[prop.Id].Stock) != (prop.Min, prop.Size, prop.Stock))
                    Add($"picture draws another '{prop.Id}' than an earlier step");
            // A part shown in place before the step that adds it leaves that step with nothing to show.
            foreach (var move in picture.Moves)
                foreach (var part in result.Parts.Where(p => p.Step > step.Number && move.PartIds.Contains(p.Id)))
                {
                    var added = result.Steps.Single(s => s.Number == part.Step).Picture?.Moves.FirstOrDefault(m => m.PartIds.Contains(part.Id));
                    if ((added?.Shift ?? default, added?.Turn) == (move.Shift, move.Turn))
                        Add($"picture shows '{part.Id}' in place, which step {part.Step} adds");
                }
            if (moved.Count == 0 && picture.Props.Count == 0 && !result.Parts.Any(p => p.Step <= step.Number))
                Add("picture is empty");
            if (picture.View == default || picture.Focus is { Size: var size } && (size.X <= 0 || size.Y <= 0 || size.Z <= 0))
                Add("picture looks at nothing");
            foreach (var mark in picture.Marks.Where(m => m.Measure))
            {
                var (x, y, z) = ((double)(mark.To.X - mark.From.X), (double)(mark.To.Y - mark.From.Y), (double)(mark.To.Z - mark.From.Z));
                if (InchFormatter.Format((decimal)Math.Sqrt(x * x + y * y + z * z)) != mark.Text.Replace(" or less", "").Replace(" or more", ""))
                    Add($"mark '{mark.Text}' isn't that long");
            }
            if (step.Lines.Any(l => string.IsNullOrWhiteSpace(l) || l.Any(c => c is < ' ' or > '~')))
                Add("a line is empty or not plain ASCII");
        }
    }

    /// <summary>
    /// Checks camera directions even when the plan has no step text. Once a step sets any CR-21
    /// text field, every step needs a phase and caption.
    /// </summary>
    private static void CheckStepText(PlanResult result, PlanIdentity? identity, List<ResultProblem> problems)
    {
        if (identity is not null && identity.DefaultView == default)
            problems.Add(new(CheckRule.StepText, $"Plan {identity}: default view must be nonzero."));

        foreach (var step in result.Steps)
            if (step.View == new Vec3())
                problems.Add(new(CheckRule.StepText, $"Step {step.Number}: view must be nonzero."));

        CheckPictures(result, problems);

        // Before the text opt-in: a plan can draw a layout without declaring words (CR-40).
        foreach (var step in result.Steps)
        {
            if (step.Layout is not { } layout) continue;
            if (layout.Count == 0)
                problems.Add(new(CheckRule.StepText, $"Step {step.Number}: layout is empty."));
            foreach (var repeated in layout.GroupBy(p => p.Id, StringComparer.Ordinal).Where(g => g.Count() > 1))
                problems.Add(new(CheckRule.StepText, $"Step {step.Number}: layout repeats part id '{repeated.Key}'."));
        }

        if (result.Steps.All(s => s.Phase is null && s.Caption is null && s.Check is null && s.Caution is null
                                  && s.People == 1 && s.WorksOn.Count == 0))
        {
            return;
        }

        void Add(AssemblyStep step, string what) => problems.Add(new(CheckRule.StepText, $"Step {step.Number}: {what}."));

        void CheckText(AssemblyStep step, string field, string? text, int max, bool required, int maxSentences)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                if (required || text is not null)
                {
                    Add(step, $"{field} is empty");
                }
            }
            else if (text.Length > max)
            {
                Add(step, $"{field} is {text.Length} characters; the limit is {max}");
            }
            else if (text.Any(c => c is < ' ' or > '~'))
            {
                Add(step, $"{field} must be plain ASCII text");
            }
            else if (System.Text.RegularExpressions.Regex.Matches(text, @"[.!?](\s|$)").Count > maxSentences)
            {
                Add(step, $"{field} has more than {maxSentences} sentences");
            }
        }

        var partIds = result.Parts.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var finishedPhases = new HashSet<string>(StringComparer.Ordinal);
        string? current = null;
        foreach (var step in result.Steps)
        {
            var phase = step.Phase?.Trim();
            if (string.IsNullOrEmpty(phase) || phase.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length > 4)
            {
                Add(step, "phase must be 1 to 4 words");
            }
            else if (phase.Any(c => c is < ' ' or > '~'))
            {
                Add(step, "phase must be plain ASCII text");
            }
            else if (phase != current)
            {
                if (current is not null)
                {
                    finishedPhases.Add(current);
                }

                if (finishedPhases.Contains(phase))
                {
                    Add(step, $"phase '{phase}' comes back after another phase started");
                }

                current = phase;
            }

            if (string.IsNullOrWhiteSpace(step.Title))
            {
                Add(step, "title is empty");
            }

            CheckText(step, "caption", step.Caption, MaxCaption, required: true, maxSentences: 4);   // the workbench's strips (FC-D61)
            CheckText(step, "check", step.Check, MaxCheckOrCaution, required: false, maxSentences: 3);   // "Tight?" counts as one (TW-D40)
            CheckText(step, "caution", step.Caution, MaxCheckOrCaution, required: false, maxSentences: 2);

            if (step.People is not (1 or 2))
            {
                Add(step, $"people is {step.People}; it must be 1 or 2");
            }

            foreach (var id in step.WorksOn.Distinct(StringComparer.Ordinal).Where(id => !partIds.Contains(id)))
            {
                Add(step, $"works on part id '{id}', which isn't in the result");
            }
        }
    }
}
