using Plans.Core.Engine;
using Plans.Core.Plans.ToteWall;

namespace Plans.Api.Configuration;

/// <summary>How the API plugs the plan engine in (ST-08 Req 6).</summary>
public static class PlansServiceCollectionExtensions
{
    /// <summary>
    /// Registers every plan, the <see cref="IPlanCatalog"/> built from them and the configure
    /// pipeline (<see cref="PlanEngine"/>). The reference data comes from <c>AddPlansData</c>.
    /// </summary>
    /// <remarks>
    /// Each real plan is added here by its own epic, one line per version, e.g.
    /// <c>services.AddSingleton&lt;IPlanGenerator, ToteWallV1&gt;();</c>. Nothing else in the API
    /// names a plan.
    /// Plans announced but not built (CR-17) are added as <see cref="PlanIdentity"/> with status
    /// Coming; building one means registering it as a plan and removing its announcement.
    /// </remarks>
    public static IServiceCollection AddPlans(this IServiceCollection services)
    {
        // Real plans go here, one line per version.
        services.AddSingleton<IPlanGenerator, ToteWallV1>();

        // Announced plans go here, one line each.
        services.AddSingleton(Announced("drill-battery-wall", "Power tool & battery rack", position: 2));
        services.AddSingleton(Announced("file-cabinet-workbench", "File cabinet workbench", position: 3));

        services.AddSingleton<IPlanCatalog>(sp => new PlanCatalog(sp.GetServices<IPlanGenerator>(), sp.GetServices<PlanIdentity>()));
        services.AddSingleton<PlanEngine>();
        return services;
    }

    private static PlanIdentity Announced(string id, string name, int position) => new()
    {
        Id = id, Version = 1, Name = name, Status = PlanStatus.Coming, Access = PlanAccess.Free,
        Category = "Storage", Summary = "Plan being drawn up now.", Position = position,
    };
}
