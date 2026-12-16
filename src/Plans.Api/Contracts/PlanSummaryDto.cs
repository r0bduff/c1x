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
    int? Price,
    PlanSkill Skill,
    string SkillText,
    string Time,
    bool Released)
{
    public static PlanSummaryDto From(PlanIdentity identity) => new(
        identity.Id, identity.Version, identity.Name, identity.Status, identity.Access, identity.Category, identity.Summary,
        identity.Area, identity.Price, identity.Skill, DisplayText.For(identity.Skill), identity.Time, identity.IsReleased);
}
