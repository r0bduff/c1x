namespace Plans.Core.Results;

/// <summary>A turn about a line through <see cref="Origin"/> along <see cref="About"/>, right-hand rule.</summary>
public sealed record PictureTurn(Axis About, Vec3 Origin, decimal Degrees);

/// <summary>
/// Parts drawn away from where they end up, moved together as one stiff piece: turned first, then shifted.
/// A frame lying on the floor is one move.
/// </summary>
public sealed record PictureMove(IReadOnlyList<string> PartIds, Vec3 Shift, PictureTurn? Turn = null)
{
    /// <summary>Where these parts come in from, when not from the picture's own <see cref="StepPicture.From"/>.</summary>
    public Vec3? From { get; init; }
}

/// <summary>
/// An orange line with its words. A measurement (<see cref="Measure"/>) has an end tick at both ends and its words at
/// the middle; a pencil mark is a plain line with its words, if any, at <see cref="To"/>.
/// </summary>
public sealed record PictureMark(Vec3 From, Vec3 To, string Text, bool Measure = true);

/// <summary>
/// What a step's picture shows (PE-D40), so a client draws any plan's steps without knowing the plan. Drawn: every part
/// installed so far, every part in <see cref="Moves"/> (installed or not) and <see cref="Props"/>.
/// </summary>
public sealed record StepPicture
{
    /// <summary>Camera direction, from what is looked at toward the eye.</summary>
    public required Vec3 View { get; init; }

    /// <summary>The box to fill the picture with. Null is the whole finished build.</summary>
    public PlanExtent? Focus { get; init; }

    public IReadOnlyList<PictureMove> Moves { get; init; } = [];

    /// <summary>Parts left out of this step's picture though they are installed, e.g. the base while the box is built beside it.</summary>
    public IReadOnlyList<string> Hides { get; init; } = [];

    /// <summary>Shown before a paid plan is purchased, without its marks and props (PA-D4).</summary>
    public bool Free { get; init; }

    /// <summary>How far away a new part starts before it moves into place, e.g. (0, 0, 44) from the front. Null: it appears in place.</summary>
    public Vec3? From { get; init; }

    public IReadOnlyList<PictureMark> Marks { get; init; } = [];

    /// <summary>Extra pieces drawn for this step only and never counted, e.g. a board not cut to size yet.</summary>
    public IReadOnlyList<Part> Props { get; init; } = [];
}
