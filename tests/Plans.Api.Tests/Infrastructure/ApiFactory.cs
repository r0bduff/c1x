using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Plans.Api.Configuration;
using Plans.Core.Engine;
using Plans.Core.Reference;
using Plans.Core.Tests.Engine;
using Plans.Data;

namespace Plans.Api.Tests.Infrastructure;

/// <summary>
/// Starts the real API (its <c>Program.cs</c>) in memory with no database (ST-08 Req 7): the
/// database start-up step is swapped for one that does nothing, and the reference data comes
/// from ST-05's <see cref="InMemoryReferenceDataProvider"/>. Production start-up is unchanged:
/// the connection string below only gets past <c>AddPlansData</c>'s fail-fast check; nothing
/// ever connects with it.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// A placeholder that satisfies <c>AddPlansData</c>. <c>.invalid</c> is a reserved top-level
    /// domain, so even a mistaken connection attempt could never reach a real server.
    /// </summary>
    private const string UnusedConnectionString = "Host=no-database.invalid;Database=plans;Username=none;Password=none";

    /// <summary>The plans to register; ST-05's <c>test-shelf@1</c> by default.</summary>
    public IReadOnlyList<IPlanGenerator> Plans { get; init; } = [new TestShelfPlan()];

    /// <summary>
    /// False (the default) swaps every plan <c>AddPlans()</c> registered for <see cref="Plans"/>, so a
    /// test sees only the plans it asked for. True keeps the real registrations, to prove them.
    /// </summary>
    public bool KeepRegisteredPlans { get; init; }

    public IReferenceDataProvider ReferenceData { get; init; } = InMemoryReferenceDataProvider.Default();

    /// <summary>
    /// <c>Testing</c> keeps <c>appsettings.Development.json</c> out of the way; use
    /// <c>Development</c> to see what only Development serves (the OpenAPI document).
    /// </summary>
    public string Environment { get; init; } = "Testing";

    /// <summary>Replaces the build info baked into the assembly (EP-Release-Pipeline/ST-01); null keeps the real one.</summary>
    public BuildInfo? Build { get; init; }

    /// <summary>
    /// A folder to serve as <c>wwwroot</c>, e.g. one holding an <c>index.html</c> to prove a path
    /// isn't swallowed by the SPA fallback; null keeps the default.
    /// </summary>
    public string? WebRoot { get; init; }

    /// <summary>Plans announced but not built (CR-17), added to the registrations.</summary>
    public IReadOnlyList<PlanIdentity> Announced { get; init; } = [];

    /// <summary>The UAT setting <c>Plans:ShowUnreleased</c> (CR-20); off, like the live site, by default.</summary>
    public bool ShowUnreleased { get; init; }

    /// <summary>
    /// <c>Plans:Released</c> (CR-45). Tests of paid plans want them served, so every paid one is by default;
    /// the live site's default is empty.
    /// </summary>
    public string Released { get; init; } = "test-shelf,drill-battery-wall,file-cabinet-workbench,cold-frame";

    /// <summary>Extra configuration, e.g. <c>RateLimiting:Configure:PermitLimit</c>.</summary>
    public IReadOnlyDictionary<string, string> Settings { get; init; } = new Dictionary<string, string>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environment);
        if (WebRoot is not null)
            builder.UseWebRoot(WebRoot);
        builder.UseSetting("ConnectionStrings:Plans", UnusedConnectionString);
        builder.UseSetting("Plans:ShowUnreleased", ShowUnreleased ? "true" : "false");
        builder.UseSetting("Plans:Released", Released);
        foreach (var (key, value) in Settings)
            builder.UseSetting(key, value);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IPlansDatabaseStartup>();
            services.AddSingleton<IPlansDatabaseStartup, NoDatabase>();

            services.RemoveAll<IReferenceDataProvider>();
            services.AddSingleton(ReferenceData);

            if (!KeepRegisteredPlans)
            {
                services.RemoveAll<IPlanGenerator>();
                services.RemoveAll<PlanIdentity>();   // announced plans too (CR-17)
            }
            foreach (var plan in Plans)
                services.AddSingleton(plan);
            foreach (var teaser in Announced)
                services.AddSingleton(teaser);

            if (Build is not null)
            {
                services.RemoveAll<BuildInfo>();
                services.AddSingleton(Build);
            }
        });
    }

    /// <summary>There is no database to migrate or warm.</summary>
    private sealed class NoDatabase : IPlansDatabaseStartup
    {
        public void Prepare()
        {
        }
    }
}
