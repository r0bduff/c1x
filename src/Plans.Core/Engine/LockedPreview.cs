using Plans.Core.Results;

namespace Plans.Core.Engine;

/// <summary>
/// What a paid plan shows before it is bought (EP-Paid-Plans/ST-01 Req 5, PA-D4): part sizes, positions and cut
/// numbers to the nearest 1/2", and steps without their words. Everything else is left as it is.
/// </summary>
internal static class LockedPreview
{
    public static PlanResult Of(PlanResult result) => result with
    {
        Parts = [.. result.Parts.Select(part => part with
        {
            Length = Size(part.Length),
            Width = Size(part.Width),
            Thickness = Size(part.Thickness),
            Min = new Vec3(Position(part.Min.X), Position(part.Min.Y), Position(part.Min.Z)),
            Cuts = [.. part.Cuts.Select(Blur)],
        })],
        Steps = [.. result.Steps.Select(step => step with { Caption = null, Check = null, Caution = null })],
    };

    private static Cut Blur(Cut cut) => cut switch
    {
        Hole h => new Hole(Position(h.U), Position(h.V), Size(h.Diameter)),
        Slot s => new Slot(s.Edge, Position(s.Center), Size(s.Width), Size(s.Length)),
        Clip c => new Clip(c.Corner, Size(c.DU), Size(c.DV)),
        _ => throw new NotSupportedException($"Cut type {cut.GetType().Name} has no locked preview."),
    };

    private static decimal Position(decimal inches) => Math.Round(inches * 2, MidpointRounding.AwayFromZero) / 2;

    // A thin sheet (under 1/4") would round away to nothing, so a size never goes below 1/2".
    private static decimal Size(decimal inches) => Math.Max(0.5m, Position(inches));
}
