using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Plans.Data;

/// <summary>
/// Used only by the <c>dotnet ef</c> tool (e.g. <c>dotnet ef migrations add &lt;Name&gt; --project
/// src/Plans.Data</c>) to build the model without starting the API. Adding a migration doesn't
/// connect to a database, so the connection string here is a placeholder.
/// </summary>
internal sealed class PlansDbContextDesignTimeFactory : IDesignTimeDbContextFactory<PlansDbContext>
{
    public PlansDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PlansDbContext>()
            .UseNpgsql("Host=localhost;Database=plans_design_time")
            .Options);
}
