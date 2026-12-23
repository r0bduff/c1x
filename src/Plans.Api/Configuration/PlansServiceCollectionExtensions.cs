using Plans.Core.Engine;
using Plans.Core.Plans.ColdFrame;
using Plans.Core.Plans.FileCabinetWorkbench;
using Plans.Core.Plans.PowerWall;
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
        services.AddSingleton<IPlanGenerator, FileCabinetWorkbenchV1>();
        services.AddSingleton<IPlanGenerator, PowerWallV1>();
        services.AddSingleton<IPlanGenerator, ColdFrameV1>();

        services.AddLogging(); // the catalog logs what it serves (CR-45)
        services.AddSingleton<IPlanCatalog>(BuildCatalog);
        services.AddSingleton<PlanEngine>();
        // CR-25 Req 5: each store's affiliate tag, from Stores__HomeDepot__Tag and Stores__Lowes__Tag.
        services.AddOptions<StoresOptions>().BindConfiguration("Stores");
        return services;
    }

    // A singleton that Program.cs resolves at start-up, so these lines are logged once per start.
    private static PlanCatalog BuildCatalog(IServiceProvider services)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var released = (configuration["Plans:Released"] ?? "")
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.Ordinal).ToList();
        var plans = services.GetServices<IPlanGenerator>().ToList();
        var catalog = new PlanCatalog(plans, services.GetServices<PlanIdentity>(),
            // CR-20 Req 4: UAT sets Plans__ShowUnreleased; the live stack never does.
            showUnreleased: configuration.GetValue<bool>("Plans:ShowUnreleased"), released: released);

        var logger = services.GetRequiredService<ILogger<PlanCatalog>>();
        var paid = plans.Select(plan => plan.Identity).Where(plan => plan.Access == PlanAccess.Paid).ToList();

        // CR-45 Req 5: ignored, never fatal. A Coming plan stays hidden, so naming it does nothing.
        foreach (var id in released.Where(id => !paid.Any(plan => plan.Id == id && plan.IsReleased)))
            logger.LogWarning("Plans:Released names \"{PlanId}\", which isn't a live paid plan. It is ignored.", id);

        var byServed = paid.Select(plan => plan.Id).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
            .ToLookup(id => catalog.Get(id) is not null);
        logger.LogInformation("Paid plans served: {Served}. Hidden: {Hidden}.", Names(byServed[true]), Names(byServed[false]));
        return catalog;

        static string Names(IEnumerable<string> ids) => string.Join(", ", ids) is { Length: > 0 } names ? names : "none";
    }
}
