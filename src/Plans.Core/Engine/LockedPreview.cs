using Plans.Core.Results;

namespace Plans.Core.Engine;

/// <summary>
/// What a paid plan shows before it is bought (EP-Paid-Plans/ST-01 Req 5, PA-D4): part sizes, positions, offsets and
/// cut numbers to the nearest 1/2", angles as a plain slope, and steps without their words. Only the steps that
/// put a part on keep a picture, so the preview plays the assembly and no measuring or cutting. Everything else is left
/// as it is.
/// </summary>
internal static class LockedPreview
{
    public static PlanResult Of(PlanResult result) => result with
    {
        Parts = [.. result.Parts.Select(BlurPart)],
        Pivots = [.. result.Pivots.Select(pivot => pivot with { Origin = Position(pivot.Origin) })],
        Slides = [.. result.Slides.Select(slide => slide with { OpenDistance = Position(slide.OpenDistance) })],
        Steps = [.. result.Steps.Select(step => step with
        {
            Caption = null, Check = null, Caution = null, Tip = null, Layout = null, Lines = [],
            Picture = step.Picture is { } picture && result.Parts.Any(part => part.Step == step.Number) ? Blur(picture) : null,
        })],
    };

    private static StepPicture Blur(StepPicture picture) => picture with
    {
        Focus = picture.Focus is { } box ? new(Position(box.Min), Position(box.Size)) : null,
        Moves = [.. picture.Moves.Select(move => move with
        {
            Shift = Position(move.Shift),
            Turn = move.Turn is { } turn ? turn with { Origin = Position(turn.Origin) } : null,
        })],
        Marks = [], Props = [], Key = null,
    };

    private static Part BlurPart(Part part)
    {
        // The tool catalog already publishes these dimensions.
        decimal BlankDimension(decimal inches) => part.Shape == PartShape.Tool ? inches : Size(inches);

        return part with
        {
            Length = BlankDimension(part.Length),
            Width = BlankDimension(part.Width),
            Thickness = BlankDimension(part.Thickness),
            Min = Position(part.Min),
            Rotation = part.Rotation is { } turn ? new InPlaneRotation(1m, Ratio(turn.Rise, turn.Run), turn.About) : null,
            Cuts = [.. part.Cuts.Select(Blur)],
            Explode = part.Explode is { } offset ? Position(offset) : null,
        };
    }

    private static Cut Blur(Cut cut) => cut switch
    {
        Hole h => new Hole(Position(h.U), Position(h.V), Size(h.Diameter)),
        Slot s => new Slot(s.Edge, Position(s.Center), Size(s.Width), Size(s.Length)),
        Clip c => new Clip(c.Corner, Size(c.DU), Size(c.DV)),
        Bevel b => b with { Slope = Slope.FromRiseRun(Ratio(b.Slope.Rise, b.Slope.Run), 1m) },
        _ => throw new NotSupportedException($"Cut type {cut.GetType().Name} has no locked preview."),
    };

    private static decimal Position(decimal inches) => Math.Round(inches * 2, MidpointRounding.AwayFromZero) / 2;

    private static Vec3 Position(Vec3 at) => new(Position(at.X), Position(at.Y), Position(at.Z));

    // A thin sheet (under 1/4") would round away to nothing, so a size never goes below 1/2".
    private static decimal Size(decimal inches) => Math.Max(0.5m, Position(inches));

    // A plan's rise and run can be real part sizes; the slope to three places draws the same and doesn't give them
    // away. Never 0, which isn't a turn.
    private static decimal Ratio(decimal rise, decimal run) =>
        Math.Round(rise / run, 3) is var ratio and not 0m ? ratio : Math.Sign(rise) * 0.001m;
}
