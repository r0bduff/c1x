using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Plans.Data.Accounts;

/// <summary>
/// Device keys and what a device holds (EP-Paid-Plans/ST-01 Req 3, 4, PA-D17). A key is returned once, when issued;
/// only its hash is stored, and it is never logged.
/// </summary>
public sealed class Devices(IDbContextFactory<PlansDbContext> contexts)
{
    /// <summary>The request header a browser sends its key in.</summary>
    public const string Header = "X-Device-Key";

    private const int KeyBytes = 32;
    private static readonly int KeyLength = Base64Url.GetEncodedLength(KeyBytes);

    /// <summary>A new device, joined to <paramref name="personId"/> when given; returns its key.</summary>
    public async Task<string> IssueAsync(long? personId = null)
    {
        await using var db = await contexts.CreateDbContextAsync();
        var key = Add(db, personId);
        await db.SaveChangesAsync();
        return key;
    }

    /// <summary>The device this key belongs to, or null (no key and an unknown one are the same). Notes it was seen.</summary>
    public async Task<Device?> ResolveAsync(string? key)
    {
        // Anything that can't be a key never reaches the database.
        if (key is null || key.Length != KeyLength)
            return null;

        await using var db = await contexts.CreateDbContextAsync();
        var device = await FindAsync(db, key);
        var now = DateTimeOffset.UtcNow;
        if (device is not null && now - device.LastSeenAt >= TimeSpan.FromHours(1))
        {
            device.LastSeenAt = now;
            await db.SaveChangesAsync();
        }

        return device;
    }

    /// <summary>The unrefunded purchases of this device's person, newest first.</summary>
    public async Task<IReadOnlyList<Purchase>> PurchasesAsync(string? key)
    {
        return await PurchasesForAsync(await ResolveAsync(key));
    }

    public async Task<IReadOnlyList<Purchase>> PurchasesForAsync(Device? device)
    {
        if (device?.PersonId is not { } personId)
            return [];

        await using var db = await contexts.CreateDbContextAsync();
        return await db.Purchases.AsNoTracking()
            .Where(p => p.PersonId == personId && p.RefundedAt == null)
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .ToListAsync();
    }

    /// <summary>Whether this device owns the plan, any version (PA-D2), by a purchase that isn't refunded (PA-D18).</summary>
    public async Task<bool> OwnsAsync(string? key, string planId) =>
        (await PurchasesAsync(key)).Any(p => p.PlanId == planId);

    public async Task<IReadOnlyList<SavedBuild>> BuildsForAsync(Device? device, string[] accessiblePlans)
    {
        if (device is null || accessiblePlans.Length == 0)
            return [];

        await using var db = await contexts.CreateDbContextAsync();
        return await db.Builds.AsNoTracking()
            .Where(b => (b.DeviceId == device.Id || b.PersonId == device.PersonId) && accessiblePlans.Contains(b.PlanId))
            .OrderByDescending(b => b.UpdatedAt).ThenByDescending(b => b.Id).Take(20).ToListAsync();
    }

    internal static string Add(PlansDbContext db, long? personId)
    {
        var key = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(KeyBytes));
        db.Devices.Add(new Device { KeyHash = Hash(key), PersonId = personId });
        return key;
    }

    /// <summary>
    /// Joins this key's device to the person, or adds a new one and returns its key (PA-D17). The caller saves.
    /// </summary>
    internal static async Task<string?> JoinAsync(PlansDbContext db, long personId, string? key, DateTimeOffset now)
    {
        if (await FindAsync(db, key) is not { } device)
            return Add(db, personId);

        device.PersonId = personId;
        device.LastSeenAt = now;
        // Persist the join even when the requested person matched the value we originally read.
        db.Entry(device).Property(d => d.PersonId).IsModified = true;
        return null;
    }

    internal static Task<Device?> FindAsync(PlansDbContext db, string? key)
    {
        if (key is null || key.Length != KeyLength)
            return Task.FromResult<Device?>(null);
        var hash = Hash(key);
        return db.Devices.SingleOrDefaultAsync(d => d.KeyHash == hash);
    }

    private static byte[] Hash(string key) => SHA256.HashData(Encoding.UTF8.GetBytes(key));
}
