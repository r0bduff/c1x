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

    /// <summary>The purchases this device may open (PA-D18), without refunded and failed ones (PA-D28): its person's, then the rest, each newest first.</summary>
    public async Task<IReadOnlyList<Purchase>> PurchasesAsync(string? key)
    {
        return await PurchasesForAsync(await ResolveAsync(key));
    }

    public async Task<IReadOnlyList<Purchase>> PurchasesForAsync(Device? device)
    {
        if (device is null)
            return [];

        await using var db = await contexts.CreateDbContextAsync();
        // Its person's, and any it paid for (PA-D25) or kept from an earlier person (DF-012). A deleted person's orders have no person: never match on null.
        return await db.Purchases.AsNoTracking().Open()
            .Where(p => (device.PersonId != null && p.PersonId == device.PersonId)
                || db.DevicePurchases.Any(g => g.DeviceId == device.Id && g.PurchaseId == p.Id))
            // Callers take the first of a plan as the buyer: its own person comes before one it kept (DF-012).
            .OrderByDescending(p => p.PersonId != null && p.PersonId == device.PersonId)
            .ThenByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .ToListAsync();
    }

    /// <summary>The purchase that opens this plan on this device, any version (PA-D2); null when it owns none.</summary>
    public async Task<Purchase?> PurchaseOfAsync(Device? device, string planId) =>
        (await PurchasesForAsync(device)).FirstOrDefault(p => p.PlanId == planId);

    /// <summary>Whether this device owns the plan, any version (PA-D2), by a purchase that isn't refunded or failed (PA-D18).</summary>
    public async Task<bool> OwnsAsync(string? key, string planId) =>
        await PurchaseOfAsync(await ResolveAsync(key), planId) is not null;

    /// <summary>The builds this device may see (PA-D18), one per plan: the last one worked on (PA-D30), newest first.</summary>
    public async Task<IReadOnlyList<SavedBuild>> BuildsForAsync(Device? device, string[] accessiblePlans)
    {
        if (device is null || accessiblePlans.Length == 0)
            return [];

        await using var db = await contexts.CreateDbContextAsync();
        var builds = await db.Builds.AsNoTracking()
            .Where(b => (b.DeviceId == device.Id || b.PersonId == device.PersonId) && accessiblePlans.Contains(b.PlanId))
            .OrderByDescending(b => b.UpdatedAt).ThenByDescending(b => b.Id).ToListAsync();
        // A device can see builds from two emails.
        return [.. builds.DistinctBy(b => b.PlanId).Take(20)];
    }

    internal static string Add(PlansDbContext db, long? personId)
    {
        var key = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(KeyBytes));
        db.Devices.Add(new Device { KeyHash = Hash(key), PersonId = personId });
        return key;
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
