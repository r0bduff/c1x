using Microsoft.Extensions.DependencyInjection;
using Plans.Data.Tests.Infrastructure;

namespace Plans.Data.Tests;

/// <summary>ST-07 Req 6: the app refuses to start, clearly, without a database connection string.</summary>
public class StartupConfigurationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ST07_Req6_AddPlansDataRejectsAMissingConnectionString(string? connectionString)
    {
        var error = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddPlansData(connectionString));

        Assert.Contains("ConnectionStrings__Plans", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ST08_Req7_AddPlansDataRegistersTheRealDatabaseStartup()
    {
        // The API tests swap this step out to run without a database; production must not.
        var registration = Assert.Single(new ServiceCollection().AddPlansData("Host=x"),
            d => d.ServiceType == typeof(IPlansDatabaseStartup));

        Assert.Equal(typeof(PlansDatabaseStartup), registration.ImplementationType);
    }

    [Fact]
    public void ST07_Req6_AppStartFailsClearlyWithoutAConnectionString()
    {
        using var app = new PlansAppFactory(connectionString: null);

        var error = Assert.Throws<InvalidOperationException>(() => app.CreateClient());

        Assert.Contains("ConnectionStrings__Plans", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ST07_Req6_AppStartUsesTheConfiguredConnectionString()
    {
        // Proves the test factory's setting reaches Program.cs: with an unreachable server, start
        // gets past the missing-string check and fails trying to migrate.
        using var app = new PlansAppFactory("Host=127.0.0.1;Port=1;Database=plans;Username=x;Password=x;Timeout=2");

        var error = Assert.ThrowsAny<Exception>(() => app.CreateClient());

        // The failure is Npgsql failing to reach 127.0.0.1:1, somewhere in the exception chain.
        Assert.Contains(Chain(error), e => e is Npgsql.NpgsqlException or System.Net.Sockets.SocketException);
        Assert.DoesNotContain("ConnectionStrings__Plans", error.ToString(), StringComparison.Ordinal);
    }

    private static IEnumerable<Exception> Chain(Exception error)
    {
        for (Exception? e = error; e is not null; e = e.InnerException)
        {
            yield return e;
            if (e is AggregateException aggregate)
                foreach (var inner in aggregate.InnerExceptions.SelectMany(Chain))
                    yield return inner;
        }
    }
}
