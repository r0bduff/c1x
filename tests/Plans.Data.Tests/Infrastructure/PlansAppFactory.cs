using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Plans.Data.Tests.Infrastructure;

/// <summary>
/// Starts the real API (its <c>Program.cs</c>) in memory with the given connection string, the
/// way <c>ConnectionStrings__Plans</c> supplies it in production. The <c>Testing</c> environment
/// keeps <c>appsettings.Development.json</c> (and its local connection string) out of the way.
/// </summary>
public sealed class PlansAppFactory(string? connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Plans", connectionString ?? "");
    }
}
