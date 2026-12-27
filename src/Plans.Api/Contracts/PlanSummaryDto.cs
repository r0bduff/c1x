using System.Text.Json.Serialization;
using Plans.Core.Engine;

namespace Plans.Api.Contracts;

/// <summary>One plan in the catalog list (ST-08 Req 1): the latest version's identity.</summary>
public sealed record PlanSummaryDto(
    string Id,
    int Version,
    string Name,
    PlanStatus Status,
    PlanAccess Access,
    string Category,
    string Summary,
    PlanArea Area,
    PlanBuild Build,
    PlanSkill Skill,
    string SkillText,
    string Time,
    bool Released)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? PriceCents { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? PriceNowCents { get; init; }

    /// <summary>The first version whose steps carry a <c>picture</c>. When absent, no version's steps do.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? PicturesFrom { get; init; }

    public static PlanSummaryDto From(PlanIdentity identity) => new(
        identity.Id, identity.Version, identity.Name, identity.Status, identity.Access, identity.Category, identity.Summary,
        identity.Area, identity.Build, identity.Skill, DisplayText.For(identity.Skill), identity.Time, identity.IsReleased)
    {
        PriceCents = identity.PriceCents,
        PriceNowCents = identity.PriceNowCents,
        PicturesFrom = identity.PicturesFrom,
    };
}
