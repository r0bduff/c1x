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
        services.AddSingleton(Announced("drill-battery-wall", "Power tool and battery wall",
            "Drills hang by the handle, with chargers and spare batteries on a shelf above.",
            position: 2, PlanArea.GarageAndHome, priceCents: 1000, PlanSkill.BeginnerPlus, "One day"));
        services.AddSingleton(Announced("file-cabinet-workbench", "File cabinet workbench",
            "Old desk cabinets become a shop counter, with a miter saw station if you want one.",
            position: 3, PlanArea.Workshop, priceCents: 1500, PlanSkill.BeginnerPlus, "One to two weekends"));

        services.AddSingleton<IPlanCatalog>(sp => new PlanCatalog(
            sp.GetServices<IPlanGenerator>(), sp.GetServices<PlanIdentity>(),
            // CR-20 Req 4: UAT sets Plans__ShowUnreleased; the live stack never does.
            showUnreleased: sp.GetRequiredService<IConfiguration>().GetValue<bool>("Plans:ShowUnreleased")));
        services.AddSingleton<PlanEngine>();
        // CR-25 Req 5: each store's affiliate tag, from Stores__HomeDepot__Tag and Stores__Lowes__Tag.
        services.AddOptions<StoresOptions>().BindConfiguration("Stores");
        return services;
    }

    private static PlanIdentity Announced(
        string id, string name, string summary, int position, PlanArea area, int priceCents, PlanSkill skill, string time) => new()
    {
        Id = id, Version = 1, Name = name, Status = PlanStatus.Coming, Access = PlanAccess.Paid,
        Category = "Storage", Summary = summary, Position = position,
        Area = area, PriceCents = priceCents, Build = PlanBuild.FirstBuild, Skill = skill, Time = time,
    };
}
