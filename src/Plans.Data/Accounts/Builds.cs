using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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

    /// <summary>The person's one build of this plan (PA-D30), at whatever size it is.</summary>
    public async Task<SavedBuild?> FindAsync(long personId, string planId)
    {
        await using var db = await contexts.CreateDbContextAsync();
        return await FindAsync(db, personId, planId);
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
            // Either this plan's build saved at the same moment, or (rarely) an id already taken: try another.
            catch (DbUpdateException e) when (attempt < 3
                && e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                db.ChangeTracker.Clear();
                if (await FindAsync(db, personId, planId) is { } found)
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

    /// <summary>
    /// Moves the build to another size or version and clears its progress (DF-010). False, and nothing changed, when it
    /// has something done and <paramref name="startOver"/> doesn't say to clear it. The size it already has changes nothing.
    /// </summary>
    public async Task<bool> ChangeSizeAsync(string id, int version, string query, bool startOver)
    {
        await using var db = await contexts.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        // The lock keeps a progress write from landing between the check and the change.
        var build = await db.Builds.FromSql($"SELECT * FROM builds WHERE id = {id} FOR UPDATE").SingleAsync();
        var hash = QueryHash(build.PlanId, version, query);
        if (hash.AsSpan().SequenceEqual(build.QueryHash))
            return true;
        if (!startOver && HasSomethingDone(build.Progress))
            return false;

        (build.Version, build.Query, build.QueryHash) = (version, query, hash);
        (build.Progress, build.UpdatedAt) = (SavedBuild.EmptyProgress, clock.GetUtcNow());
        build.Revision++;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    /// <summary>
    /// Replaces the progress; the last write wins. False, and nothing saved, when the build is no longer at the size
    /// <paramref name="queryHash"/> names, or has changed size since <paramref name="revision"/>.
    /// </summary>
    public async Task<bool> SetProgressAsync(string id, byte[] queryHash, int revision, string progress)
    {
        var now = clock.GetUtcNow();
        await using var db = await contexts.CreateDbContextAsync();
        return await db.Builds.Where(b => b.Id == id && b.QueryHash == queryHash && b.Revision == revision).ExecuteUpdateAsync(set => set
            .SetProperty(b => b.Progress, progress)
            .SetProperty(b => b.UpdatedAt, now)) > 0;
    }

    /// <summary>A step finished or a shopping item ticked; the last step shown alone doesn't count.</summary>
    private static bool HasSomethingDone(string progress)
    {
        using var json = JsonDocument.Parse(progress);
        return json.RootElement.GetProperty("done").GetArrayLength() > 0
            || json.RootElement.GetProperty("have").GetArrayLength() > 0;
    }

    private static Task<SavedBuild?> FindAsync(PlansDbContext db, long personId, string planId) =>
        db.Builds.AsNoTracking().SingleOrDefaultAsync(b => b.PersonId == personId && b.PlanId == planId);
}
