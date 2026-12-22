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
        var key = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(KeyBytes));
        await using var db = await contexts.CreateDbContextAsync();
        db.Devices.Add(new Device { KeyHash = Hash(key), PersonId = personId });
        await db.SaveChangesAsync();
        return key;
    }

    /// <summary>The device this key belongs to, or null (no key and an unknown one are the same). Notes it was seen.</summary>
    public async Task<Device?> ResolveAsync(string? key)
    {
        // Anything that can't be a key never reaches the database.
        if (key is null || key.Length != KeyLength)
            return null;

        var hash = Hash(key);
        await using var db = await contexts.CreateDbContextAsync();
        var device = await db.Devices.SingleOrDefaultAsync(d => d.KeyHash == hash);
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
        if (await ResolveAsync(key) is not { PersonId: { } personId })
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

    private static byte[] Hash(string key) => SHA256.HashData(Encoding.UTF8.GetBytes(key));
}
