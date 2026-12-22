using Plans.Core.Engine;

namespace Plans.Api.Tests.Infrastructure;

/// <summary>A made-up announced plan (CR-17): the app announces none today.</summary>
public static class ComingSoon
{
    public const string Id = "coming-soon";

    public static readonly PlanIdentity Plan = new()
    {
        Id = Id, Version = 1, Name = "Coming soon", Status = PlanStatus.Coming, Access = PlanAccess.Paid, PriceCents = 1000,
        Build = PlanBuild.FirstBuild, Category = "Storage", Summary = "Plan being drawn up now.", Position = 9,
        Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
    };
}
