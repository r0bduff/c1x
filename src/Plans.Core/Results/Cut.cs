namespace Plans.Core.Results;

/// <summary>
/// A feature cut into a part's blank (PE-D6). Placed on the part's face in (u, v) from the
/// blank's minimum corner along <see cref="Part.FaceAxes"/>. For a turned part (CR-A) the (u, v)
/// frame is the blank's own, before turning: cuts turn with the part. The only cut types are
/// <see cref="Hole"/>, <see cref="Slot"/>, <see cref="Clip"/> and <see cref="Bevel"/>; new types
/// are added here deliberately, never per plan.
/// </summary>
public abstract record Cut
{
    private protected Cut()
    {
    }

    /// <summary>
    /// <c>hole</c>, <c>slot</c>, <c>clip</c> or <c>bevel</c>. Internal and abstract, so only Plans.Core can add
    /// a cut type (a record's protected copy constructor would otherwise let any assembly derive).
    /// </summary>
    internal abstract string Kind { get; }
}

/// <summary>A round hole through the thickness, centred at (<see cref="U"/>, <see cref="V"/>).</summary>
public sealed record Hole(decimal U, decimal V, decimal Diameter) : Cut
{
    internal override string Kind => "hole";
}

/// <summary>Which edge of the face a <see cref="Slot"/> opens from.</summary>
public enum SlotEdge
{
    UMin,
    UMax,
    VMin,
    VMax,
}

/// <summary>
/// A U-slot opening from one edge with a round end of radius <see cref="Width"/> / 2.
/// <see cref="Center"/> is its centre line's position along <see cref="Edge"/>; <see cref="Length"/>
/// is measured from the edge to the far end of the round end.
/// </summary>
public sealed record Slot(SlotEdge Edge, decimal Center, decimal Width, decimal Length) : Cut
{
    internal override string Kind => "slot";
}

/// <summary>Which corner of the face a <see cref="Clip"/> removes.</summary>
public enum ClipCorner
{
    UMinVMin,
    UMinVMax,
    UMaxVMin,
    UMaxVMax,
}

/// <summary>
/// A triangular corner cut: a straight line from <see cref="DU"/> along u to <see cref="DV"/>
/// along v, both measured from <see cref="Corner"/>. A full-width clip (DV = the face's v size)
/// is an angled end cut (CR-A); the cut list marks DU back from the long point.
/// </summary>
public sealed record Clip(ClipCorner Corner, decimal DU, decimal DV) : Cut
{
    internal override string Kind => "clip";

    /// <summary>The roof pitch an end cut was made from (CR-29), so its angle text can say so; not part of identity.</summary>
    public Slope? Pitch { get; private init; }

    /// <summary>
    /// A full-width angled end cut at <paramref name="slope"/> off square (a saw angle, a roof pitch
    /// or rise and run): the mark is <paramref name="width"/> × Rise / Run back from the long point.
    /// </summary>
    public static Clip EndCut(ClipCorner corner, Slope slope, decimal width, Orientation orientation)
    {
        var along = width * slope.Rise / slope.Run;
        var clip = orientation.Along(orientation.FaceAxes.U) == PartDimension.Length
            ? new Clip(corner, along, width)
            : new Clip(corner, width, along);
        return slope.IsPitch ? clip with { Pitch = slope } : clip;
    }
}

/// <summary>Which face keeps a <see cref="Bevel"/>'s long point: the one the (u, v) frame is on, or the other.</summary>
public enum LongFace
{
    Front,
    Back,
}

/// <summary>
/// A wedge off through the thickness along the whole of one face edge: the blade tilted
/// <see cref="Slope"/> off square, 1/2° to 45° (CR-29 Req 2).
/// </summary>
public sealed record Bevel(SlotEdge Edge, Slope Slope, LongFace LongFace) : Cut
{
    internal override string Kind => "bevel";
}
