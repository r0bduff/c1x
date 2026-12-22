namespace Plans.Core.Results;

/// <summary>
/// A part's finished outline in its turn plane. Face turns include clips. Length and width turns
/// use the blank's cross-section.
/// </summary>
internal static class FinishedOutline
{
    /// <summary>
    /// Corners of the finished outline in the blank's own (u, v) frame, as CR-A defines it: only
    /// clips change it. With two clips on one corner every end point is kept. Slots and holes are
    /// ignored, although a slot flush with an edge (allowed by rule 2.5) can remove a corner. Both
    /// shortcuts can only keep more of the blank than is really there, so the floor check may
    /// reject such a part but never passes one that dips below the floor (ST-03 Questions), and
    /// the extent may be a hair larger than the part but never smaller.
    /// </summary>
    public static IEnumerable<(decimal U, decimal V)> Corners(IReadOnlyList<Cut> cuts, decimal faceU, decimal faceV)
    {
        var clips = cuts.OfType<Clip>().ToList();
        foreach (var corner in Enum.GetValues<ClipCorner>())
        {
            var atCorner = clips.Where(c => c.Corner == corner).ToList();
            var cornerU = corner is ClipCorner.UMinVMin or ClipCorner.UMinVMax ? 0m : faceU;
            var cornerV = corner is ClipCorner.UMinVMin or ClipCorner.UMaxVMin ? 0m : faceV;
            if (atCorner.Count == 0)
            {
                yield return (cornerU, cornerV);
                continue;
            }

            // Each end point moves in from the corner along one edge.
            var towardU = cornerU == 0m ? 1m : -1m;
            var towardV = cornerV == 0m ? 1m : -1m;
            foreach (var clip in atCorner)
            {
                yield return (cornerU + towardU * clip.DU, cornerV);
                yield return (cornerU, cornerV + towardV * clip.DV);
            }
        }
    }

    /// <summary>
    /// The outline of a <em>turned</em> part, placed in the world: each point's coordinate along
    /// the two ordered axes of its turn plane. The centre is <c>Min + Size / 2</c>.
    /// </summary>
    public static IEnumerable<(decimal U, decimal V)> TurnedPoints(Part part, InPlaneRotation rotation)
    {
        var (u, v) = rotation.Plane(part.Orientation);
        var blankU = part.DimensionValue(part.Orientation.Along(u));
        var blankV = part.DimensionValue(part.Orientation.Along(v));
        var (cos, sin) = rotation.CosSin();
        var size = part.Size;
        var centreU = part.Min.Along(u) + size.Along(u) / 2m;
        var centreV = part.Min.Along(v) + size.Along(v) / 2m;

        var cuts = rotation.About == PartDimension.Thickness ? part.Cuts : [];
        return Corners(cuts, blankU, blankV).Select(point =>
        {
            var du = point.U - blankU / 2m;
            var dv = point.V - blankV / 2m;

            // Turning by θ from u toward v: u' = du·cos − dv·sin, v' = du·sin + dv·cos.
            return (centreU + du * cos - dv * sin, centreV + du * sin + dv * cos);
        });
    }

    /// <summary>
    /// The box that holds a part (CR-11 Req 1). Face turns use the clipped outline's bounds.
    /// Other placements use the part's own box.
    /// </summary>
    public static PlanExtent BoundsOf(Part part)
    {
        if (part.Rotation is not { About: PartDimension.Thickness } rotation)
        {
            return new PlanExtent(part.Min, part.Size);
        }

        var points = TurnedPoints(part, rotation).ToList();
        var (u, v, thickness) = (part.FaceAxes.U, part.FaceAxes.V, part.Orientation.ThicknessAxis);
        var low = new Dictionary<Axis, decimal>
        {
            [u] = points.Min(p => p.U),
            [v] = points.Min(p => p.V),
            [thickness] = part.Min.Along(thickness),
        };
        var high = new Dictionary<Axis, decimal>
        {
            [u] = points.Max(p => p.U),
            [v] = points.Max(p => p.V),
            [thickness] = part.Min.Along(thickness) + part.Thickness,
        };

        return new PlanExtent(
            new Vec3(low[Axis.X], low[Axis.Y], low[Axis.Z]),
            new Vec3(high[Axis.X] - low[Axis.X], high[Axis.Y] - low[Axis.Y], high[Axis.Z] - low[Axis.Z]));
    }
}
