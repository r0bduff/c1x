using System.Buffers.Text;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Plans.Data.Accounts;

/// <summary>Emailed links, their wrong-try history, and device joins (EP-Paid-Plans/ST-07).</summary>
public sealed class Links(IDbContextFactory<PlansDbContext> contexts, TimeProvider clock)
{
    private static readonly TimeSpan TryWindow = TimeSpan.FromHours(1);

    public async Task<Uri> IssueAsync(Person person, Purchase purchase, Uri siteUrl)
    {
        await using var db = await contexts.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var purchases = await db.Purchases.FromSql(
            $"SELECT * FROM purchases WHERE id = {purchase.Id} AND person_id = {person.Id} AND refunded_at IS NULL AND payment_failed_at IS NULL FOR SHARE").ToListAsync();
        if (purchases.Count == 0)
            throw new InvalidOperationException("The purchase is unavailable for an unlock link.");

        var url = Add(db, person.Id, siteUrl, purchaseId: purchase.Id);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return url;
    }

    public async Task<Uri> IssueAsync(Person person, SavedBuild build, Uri siteUrl)
    {
        await using var db = await contexts.CreateDbContextAsync();
        if (!await db.Builds.AnyAsync(b => b.Id == build.Id && b.PersonId == person.Id))
            throw new InvalidOperationException("The build is unavailable for an unlock link.");

        var url = Add(db, person.Id, siteUrl, buildId: build.Id);
        await db.SaveChangesAsync();
        return url;
    }

    public async Task<(long? PersonId, string? DeviceKey)> ConfirmAsync(string? token, string? email, string? deviceKey)
    {
        var hash = Hash(token);
        var normalized = People.NormalizeEmail(email);
        await using var db = await contexts.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        // Serialize attempts on this link, including the reset and the device join on success.
        var rows = await db.Links.FromSql($"SELECT * FROM links WHERE token_hash = {hash} FOR UPDATE").ToListAsync();
        var link = rows.SingleOrDefault();
        var now = clock.GetUtcNow();
        if (link is null || link.LockedUntil > now || !await IsUsableAsync(db, link))
            return default;

        var person = await db.People.FindAsync(link.PersonId);
        if (person is null)
            return default;

        string? newKey = null;
        var matched = normalized == person.Email;
        if (matched)
        {
            link.WrongAttemptTimes = [];
            link.LockedUntil = null;
            var device = await Devices.FindAsync(db, deviceKey);
            if (device is null)
                newKey = Devices.Add(db, person.Id);
            else
            {
                // The device keeps the plans it opened as the earlier person, but not their saved builds (DF-012).
                if (device.PersonId is { } earlier && earlier != person.Id)
                    await db.Database.ExecuteSqlAsync($"""
                        INSERT INTO device_purchases (device_id, purchase_id)
                        SELECT {device.Id}, id FROM purchases
                        WHERE person_id = {earlier} AND refunded_at IS NULL AND payment_failed_at IS NULL
                        ON CONFLICT DO NOTHING
                        """);
                device.PersonId = person.Id;
                device.LastSeenAt = now;
                // Persist the join even when the requested person matched the value we originally read.
                db.Entry(device).Property(d => d.PersonId).IsModified = true;
            }
        }
        else
        {
            link.WrongAttemptTimes = [.. link.WrongAttemptTimes.Where(time => now - time < TryWindow), now];
            link.LockedUntil = link.WrongAttemptTimes.Length >= 5 ? now + TryWindow : null;
        }

        link.WrongTries = link.WrongAttemptTimes.Length;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        if (!matched)
            return default;

        return (person.Id, newKey);
    }

    public async Task<bool> IsJoinedAsync(string? token, string? deviceKey)
    {
        var hash = Hash(token);
        await using var db = await contexts.CreateDbContextAsync();
        var device = await Devices.FindAsync(db, deviceKey);
        if (device?.PersonId is not { } personId)
            return false;

        return await db.Links.AnyAsync(link => link.TokenHash == hash && link.PersonId == personId
            && link.RevokedAt == null && (link.PurchaseId == null
                || db.Purchases.Any(p => p.Id == link.PurchaseId && p.RefundedAt == null && p.PaymentFailedAt == null)));
    }

    public async Task<(Person? Person, IReadOnlyList<RecoveryLink> Links)> RecoverAsync(string normalizedEmail, Uri siteUrl)
    {
        await using var db = await contexts.CreateDbContextAsync();
        var person = await db.People.SingleOrDefaultAsync(p => p.Email == normalizedEmail);
        if (person is null)
            return (null, []);

        await using var transaction = await db.Database.BeginTransactionAsync();
        // The lock orders issuance against full refunds and failed payments, which update the purchase before revoking links.
        var purchases = await db.Purchases.FromSql(
            $"SELECT * FROM purchases WHERE person_id = {person.Id} AND refunded_at IS NULL AND payment_failed_at IS NULL ORDER BY created_at DESC, id DESC FOR SHARE")
            .ToListAsync();
        var builds = await db.Builds.Where(b => b.PersonId == person.Id)
            .OrderByDescending(b => b.UpdatedAt).ThenByDescending(b => b.Id).Take(10).ToListAsync();

        var links = new List<RecoveryLink>();
        foreach (var purchase in purchases)
            links.Add(new(purchase.PlanId, null, purchase.OrderNumber, Add(db, person.Id, siteUrl, purchaseId: purchase.Id)));
        foreach (var build in builds)
            links.Add(new(build.PlanId, build.Version, $"Saved build {build.Id}", Add(db, person.Id, siteUrl, buildId: build.Id), build.Query));

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (person, links);
    }

    /// <summary>ST-02 calls this for a confirmed full refund. Repeats keep the original timestamps.</summary>
    public Task RefundPurchaseAsync(long purchaseId) => CloseAsync(purchaseId, p => p.RefundedAt);

    /// <summary>Closes a purchase whose slow payment failed (CR-15). False when it was already closed.</summary>
    public Task<bool> FailPurchaseAsync(long purchaseId) => CloseAsync(purchaseId, p => p.PaymentFailedAt);

    private async Task<bool> CloseAsync(long purchaseId, Expression<Func<Purchase, DateTimeOffset?>> closedAt)
    {
        await using var db = await contexts.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var now = clock.GetUtcNow();
        var closed = await db.Purchases
            .Where(p => p.Id == purchaseId && p.RefundedAt == null && p.PaymentFailedAt == null)
            .ExecuteUpdateAsync(p => p.SetProperty(closedAt, now));
        await db.Links.Where(l => l.PurchaseId == purchaseId && l.RevokedAt == null)
            .ExecuteUpdateAsync(l => l.SetProperty(row => row.RevokedAt, now));
        await transaction.CommitAsync();
        return closed > 0;
    }

    private static async Task<bool> IsUsableAsync(PlansDbContext db, Link link) =>
        link.RevokedAt is null && (link.PurchaseId is null ||
            await db.Purchases.AnyAsync(p => p.Id == link.PurchaseId && p.RefundedAt == null && p.PaymentFailedAt == null));

    internal static Uri Add(PlansDbContext db, long personId, Uri siteUrl, long? purchaseId = null, string? buildId = null)
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var url = new Uri(siteUrl, $"/unlock/{token}");
        db.Links.Add(new Link { TokenHash = Hash(token), PersonId = personId, PurchaseId = purchaseId, BuildId = buildId });
        return url;
    }

    private static byte[] Hash(string? token) => SHA256.HashData(Encoding.UTF8.GetBytes(token ?? ""));
}

/// <summary><c>Query</c> holds a saved build's size; null for a purchase.</summary>
public sealed record RecoveryLink(string PlanId, int? Version, string Detail, Uri Url, string? Query = null);
