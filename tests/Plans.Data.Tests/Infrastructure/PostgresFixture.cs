using Npgsql;
using Testcontainers.PostgreSql;

namespace Plans.Data.Tests.Infrastructure;

/// <summary>
/// One throwaway PostgreSQL server (in Docker, via Testcontainers) shared by every database
/// test, with the same major version as production (<c>deploy/docker-compose.yml</c>). Each test
/// asks for its own empty database, so tests can't see each other's rows. The container is
/// removed when the test run ends.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;

    public async Task InitializeAsync()
    {
        // xUnit builds fixtures even when every test using them is skipped: don't touch Docker then.
        if (DockerEnvironment.SkipReason is not null)
            return;

        _container = new PostgreSqlBuilder("postgres:18-alpine").Build();
        await _container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
            await _container.DisposeAsync();
    }

    /// <summary>Creates a new, empty database on the server and returns its connection string.</summary>
    public async Task<string> CreateEmptyDatabaseAsync()
    {
        if (_container is null)
            throw new InvalidOperationException("The PostgreSQL container isn't running (is Docker available?).");

        var name = "t_" + Guid.NewGuid().ToString("N");
        await using (var connection = new NpgsqlConnection(_container.GetConnectionString()))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
            await command.ExecuteNonQueryAsync();
        }

        // No pooling: each database would keep its idle connections, and together they pass the server's limit of 100.
        return new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = name, Pooling = false }.ConnectionString;
    }
}

/// <summary>Groups the database tests so they share one <see cref="PostgresFixture"/>.</summary>
[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "PostgreSQL";
}
