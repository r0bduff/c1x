using System.Text.Json.Serialization;
using Plans.Core.Results;

namespace Plans.Api.Contracts;

/// <summary>
/// What a step's picture shows: every part installed so far, every part in <c>moves</c> (installed or not) and
/// <c>props</c>. <c>view</c> is the camera direction.
/// </summary>
public sealed record StepPictureDto(Vec3Dto View, IReadOnlyList<PictureMoveDto> Moves,
    IReadOnlyList<PictureMarkDto> Marks, IReadOnlyList<PartDto> Props)
{
    /// <summary>The box to fill the picture with. When absent, the whole finished build.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PictureBoxDto? Focus { get; init; }

    /// <summary>How far away new parts start before they move into place. When absent, they appear in place.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Vec3Dto? From { get; init; }

    /// <summary>Installed parts left out of this step's picture. When absent, none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Hides { get; init; }

    /// <summary>What the builder does with the orange lines. When absent, there are none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Key { get; init; }

    public static StepPictureDto Of(StepPicture picture) => new(
        Vec3Dto.From(picture.View),
        [.. picture.Moves.Select(m => new PictureMoveDto(m.PartIds, Vec3Dto.From(m.Shift))
        {
            Turn = m.Turn is { } turn ? new(turn.About, Vec3Dto.From(turn.Origin), turn.Degrees) : null,
            From = m.From is { } start ? Vec3Dto.From(start) : null,
        })],
        [.. picture.Marks.Select(m => new PictureMarkDto(Vec3Dto.From(m.From), Vec3Dto.From(m.To), m.Text, m.Measure) { Dashed = m.Dashed })],
        [.. picture.Props.Select(PartDto.From)])
    {
        Focus = picture.Focus is { } box ? new(Vec3Dto.From(box.Min), Vec3Dto.From(box.Size)) : null,
        From = picture.From is { } from ? Vec3Dto.From(from) : null,
        Hides = picture.Hides.Count > 0 ? picture.Hides : null,
        Key = picture.Key,
    };
}

public sealed record PictureBoxDto(Vec3Dto Min, Vec3Dto Size);

/// <summary>Parts drawn away from where they end up, as one stiff piece: turned first, then shifted.</summary>
public sealed record PictureMoveDto(IReadOnlyList<string> PartIds, Vec3Dto Shift)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PictureTurnDto? Turn { get; init; }

    /// <summary>How far away these parts start, when not where the picture's own <c>from</c> says.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Vec3Dto? From { get; init; }
}

/// <summary>A turn about the line through <c>origin</c> along <c>about</c>, right-hand rule.</summary>
public sealed record PictureTurnDto(Axis About, Vec3Dto Origin, decimal Degrees);

/// <summary>
/// A measurement, thin with a tick at both ends and its words at the middle (left of one drawn upward, above one drawn to
/// the right, else on the other side), or an orange line the builder draws, cuts or screws along, its words at <c>to</c>.
/// One that starts where it ends is only its words, centred there.
/// </summary>
public sealed record PictureMarkDto(Vec3Dto From, Vec3Dto To, string Text, bool Measure)
{
    /// <summary>Whether it is a thin dashed line that only points something out.</summary>
    public bool Dashed { get; init; }
}
