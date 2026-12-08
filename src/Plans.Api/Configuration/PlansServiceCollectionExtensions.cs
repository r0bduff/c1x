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
    /// </remarks>
    public static IServiceCollection AddPlans(this IServiceCollection services)
    {
        // Real plans go here, one line per version.
        services.AddSingleton<IPlanGenerator, ToteWallV1>();

        services.AddSingleton<IPlanCatalog>(sp => new PlanCatalog(sp.GetServices<IPlanGenerator>()));
        services.AddSingleton<PlanEngine>();
        return services;
    }
}
