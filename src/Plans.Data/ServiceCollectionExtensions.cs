using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Plans.Core.Reference;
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
        services.AddSingleton<IReferenceDataProvider, EfReferenceDataProvider>();
        return services;
    }

    /// <summary>
    /// Brings the database up to date at app start (PE-D16): applies any pending migrations,
    /// which create the tables and seed rows on a fresh database, then loads the reference data
    /// once so the first request doesn't pay for it and a broken database stops the app early.
    /// </summary>
    public static void PreparePlansDatabase(this IServiceProvider services)
    {
        using (var scope = services.CreateScope())
            scope.ServiceProvider.GetRequiredService<PlansDbContext>().Database.Migrate();

        services.GetRequiredService<IReferenceDataProvider>().ActiveTotes();
    }
}
