using System.Globalization;
using Plans.Core.Units;

namespace Plans.Core.Results;

/// <summary>
/// The words for a part's angled cuts (CR-29 Req 5 and 6), written from the cuts so a plan never
/// types them. Degrees are worked out here, in <c>double</c>, for display only (PE-D20).
/// </summary>
public static class CutNotes
{
    /// <summary>A bevel's angle off square, e.g. <c>45°</c> or <c>14° (3 in 12)</c>.</summary>
    public static string AngleText(Bevel bevel) =>
        Text(Degrees(bevel.Slope.Rise, bevel.Slope.Run), bevel.Slope);

    /// <summary>A clip's angle off a square cut across the board: atan(along its length / across its width).</summary>
    public static string AngleText(Part part, Clip clip)
    {
        var (along, across) = AlongAcross(part, clip);
        return Text(Degrees(along, across), clip.Pitch);
    }

    /// <summary>The part's cut list note, several joined with "; "; null when it has no bevel or clip.</summary>
    public static string? For(Part part)
    {
        var notes = new List<string>();
        var bevels = part.Cuts.OfType<Bevel>().ToList();
        foreach (var rip in new[] { true, false })
        {
            var verb = rip ? "Rip" : "Bevel";
            var noun = rip ? "edge" : "end";
            foreach (var same in bevels.Where(b => RunsAlongLength(part, b.Edge) == rip).GroupBy(AngleText))
            {
                var which = same.Count() > 1 ? $"both {noun}s" : $"one {noun}";
                notes.Add($"{verb} {which} at {same.Key}");
            }
        }

        var miters = new List<(Clip Clip, decimal Along, bool FarEnd, bool FarSide)>();
        var others = new List<string>();
        foreach (var clip in part.Cuts.OfType<Clip>())
        {
            var (along, across) = AlongAcross(part, clip);
            if (along == part.Length)
            {
                var narrow = part.Width - across;
                var to = narrow == 0m ? "a point" : Inches(narrow);
                others.Add($"Taper one edge from {Inches(part.Width)} to {to}");
            }
            else if (across != part.Width)
            {
                others.Add($"Clip one corner: {Inches(clip.DU)} by {Inches(clip.DV)}");
            }
            else if (along > across * 1.732051m) // tan(60°) at the six-place precision of Slope.FromDegrees
            {
                others.Add($"Mark and cut one end: {Inches(along)} along, {Inches(across)} across");
            }
            else
            {
                var uMax = clip.Corner is ClipCorner.UMaxVMin or ClipCorner.UMaxVMax;
                var vMax = clip.Corner is ClipCorner.UMinVMax or ClipCorner.UMaxVMax;
                miters.Add(LengthAlongU(part) ? (clip, along, uMax, vMax) : (clip, along, vMax, uMax));
            }
        }

        // Two matching miters, one on each end, are one note. Long points on opposite edges means one saw setting cuts both.
        if (miters is [var a, var b] && a.FarEnd != b.FarEnd && a.Along == b.Along
            && AngleText(part, a.Clip) == AngleText(part, b.Clip))
        {
            var parallel = a.FarSide != b.FarSide ? ", parallel" : "";
            notes.Add($"Miter both ends at {AngleText(part, a.Clip)}{parallel}, mark {Inches(a.Along)} back from the long point");
        }
        else
        {
            notes.AddRange(miters.Select(m =>
                $"Miter one end at {AngleText(part, m.Clip)}, mark {Inches(m.Along)} back from the long point"));
        }

        notes.AddRange(others);
        return notes.Count == 0 ? null : string.Join("; ", notes);
    }

    private static bool LengthAlongU(Part part) => part.Orientation.Along(part.FaceAxes.U) == PartDimension.Length;

    /// <summary>A U edge (UMin, UMax) runs along v, and a V edge along u.</summary>
    private static bool RunsAlongLength(Part part, SlotEdge edge) =>
        (edge is SlotEdge.VMin or SlotEdge.VMax) == LengthAlongU(part);

    /// <summary>A clip's distances along the board's length and across its width.</summary>
    private static (decimal Along, decimal Across) AlongAcross(Part part, Clip clip) =>
        LengthAlongU(part) ? (clip.DU, clip.DV) : (clip.DV, clip.DU);

    private static double Degrees(decimal opposite, decimal adjacent) =>
        Math.Round(Math.Atan2((double)opposite, (double)adjacent) * 180 / Math.PI, 1, MidpointRounding.AwayFromZero);

    private static string Text(double degrees, Slope? slope)
    {
        var text = degrees.ToString("0.#", CultureInfo.InvariantCulture) + "°";
        return slope is { IsPitch: true }
            ? string.Create(CultureInfo.InvariantCulture, $"{text} ({slope.Rise:0.######} in {slope.Run:0.######})")
            : text;
    }

    private static string Inches(decimal value) => InchFormatter.Format(value);
}
