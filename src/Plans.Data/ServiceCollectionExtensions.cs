using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Plans.Core.Reference;
using Plans.Data.Accounts;
using Plans.Data.Reference;

namespace Plans.Data;

/// <summary>How the API plugs the database in (ST-07 Req 6).</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="PlansDbContext"/> (and a factory for it) on PostgreSQL, and the
    /// database-backed <see cref="IReferenceDataProvider"/> as a singleton.
    /// </summary>
    /// <param name="connectionString">The <c>ConnectionStrings:Plans</c> setting.</param>
    /// <exception cref="InvalidOperationException">The connection string is missing or blank.</exception>
    public static IServiceCollection AddPlansData(this IServiceCollection services, string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "No database connection string. Set ConnectionStrings:Plans, e.g. the environment variable "
                + "ConnectionStrings__Plans=\"Host=...;Database=plans;Username=...;Password=...\". "
                + "For local runs, start the database with deploy/docker-compose.local.yml (see its header).");

        services.AddDbContextFactory<PlansDbContext>(options => options.UseNpgsql(connectionString));
        services.AddSingleton(_ => new ToolCatalog(Path.Combine(AppContext.BaseDirectory, "Reference", "Tools")));
        services.AddSingleton<IReferenceDataProvider, EfReferenceDataProvider>();
        services.AddSingleton<People>();
        services.AddSingleton<Devices>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<Links>();
        services.AddSingleton<Purchases>();
        services.AddSingleton<Builds>();
        services.AddSingleton<SharedBuilds>();
        services.AddSingleton<IPlansDatabaseStartup, PlansDatabaseStartup>();
        return services;
    }

    /// <summary>
    /// Brings the database up to date at app start (PE-D16), before any request is served: runs
    /// the registered <see cref="IPlansDatabaseStartup"/>.
    /// </summary>
    public static void PreparePlansDatabase(this IServiceProvider services) =>
        services.GetRequiredService<IPlansDatabaseStartup>().Prepare();
}

/// <summary>
/// The database step of app start-up (PE-D16). A seam so the API's own tests (ST-08) can start
/// the app with in-memory reference data and no database; production always uses
/// <see cref="PlansDatabaseStartup"/>, which <see cref="ServiceCollectionExtensions.AddPlansData"/> registers.
/// </summary>
public interface IPlansDatabaseStartup
{
    void Prepare();
}

/// <summary>
/// Applies any pending migrations, which create the tables and seed rows on a fresh database,
/// then loads the reference data once so the first request doesn't pay for it and a broken
/// database stops the app early.
/// </summary>
internal sealed class PlansDatabaseStartup(IServiceProvider services) : IPlansDatabaseStartup
{
    public void Prepare()
    {
        using (var scope = services.CreateScope())
            scope.ServiceProvider.GetRequiredService<PlansDbContext>().Database.Migrate();

        services.GetRequiredService<IReferenceDataProvider>().ActiveTotes();
    }
}
