using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Plans.Data.Accounts;

/// <summary>Saved builds and their progress (EP-Paid-Plans/ST-09).</summary>
public sealed class Builds(IDbContextFactory<PlansDbContext> contexts, TimeProvider clock)
{
    private const int IdLength = 8;
    private const string Crockford = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    public static byte[] QueryHash(string planId, int version, string query) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"{planId}@{version}?{query}"));

    public async Task<SavedBuild?> FindAsync(long personId, string planId, byte[] queryHash)
    {
        await using var db = await contexts.CreateDbContextAsync();
        return await FindAsync(db, personId, planId, queryHash);
    }

    /// <summary>A new build, or the one another request saved first (<c>Added</c> false).</summary>
    public async Task<(SavedBuild Build, bool Added)> AddAsync(
        long personId, long deviceId, string planId, int version, string query)
    {
        var hash = QueryHash(planId, version, query);
        await using var db = await contexts.CreateDbContextAsync();
        for (var attempt = 1; ; attempt++)
        {
            var build = new SavedBuild
            {
                Id = RandomNumberGenerator.GetString(Crockford, IdLength), PersonId = personId, DeviceId = deviceId,
                PlanId = planId, Version = version, Query = query, QueryHash = hash,
            };
            db.Builds.Add(build);
            try
            {
                await db.SaveChangesAsync();
                return (build, true);
            }
            // Either the same build saved at the same moment, or (rarely) an id already taken: try another.
            catch (DbUpdateException e) when (attempt < 3
                && e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                db.ChangeTracker.Clear();
                if (await FindAsync(db, personId, planId, hash) is { } found)
                    return (found, false);
            }
        }
    }

    /// <summary>The build, if this device may see it (PA-D18): it saved it, or it is joined to the build's person.</summary>
    public async Task<SavedBuild?> ForDeviceAsync(Device device, string id)
    {
        // Anything that can't be an id never reaches the database.
        if (id.Length != IdLength || !id.All(Crockford.Contains))
            return null;

        await using var db = await contexts.CreateDbContextAsync();
        return await db.Builds.AsNoTracking().SingleOrDefaultAsync(b =>
            b.Id == id && (b.DeviceId == device.Id || b.PersonId == device.PersonId));
    }

    /// <summary>Replaces the progress; the last write wins.</summary>
    public async Task SetProgressAsync(string id, string progress)
    {
        var now = clock.GetUtcNow();
        await using var db = await contexts.CreateDbContextAsync();
        await db.Builds.Where(b => b.Id == id).ExecuteUpdateAsync(set => set
            .SetProperty(b => b.Progress, progress)
            .SetProperty(b => b.UpdatedAt, now));
    }

    private static Task<SavedBuild?> FindAsync(PlansDbContext db, long personId, string planId, byte[] queryHash) =>
        db.Builds.AsNoTracking().SingleOrDefaultAsync(b =>
            b.PersonId == personId && b.PlanId == planId && b.QueryHash == queryHash);
}
