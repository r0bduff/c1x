using System.Buffers.Text;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Plans.Data.Accounts;

/// <summary>Emailed links and device joins (EP-Paid-Plans/ST-07).</summary>
public sealed class Links(IDbContextFactory<PlansDbContext> contexts, TimeProvider clock)
{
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

    /// <summary>Joins the device to the link's person: the link is all it takes (PA-D33). Null when it opens nothing.</summary>
    public async Task<OpenedLink?> OpenAsync(string? token, string? deviceKey)
    {
        // Nothing else can be a token, so it never reaches the database.
        if (token?.Length != 43)
            return null;

        var hash = Hash(token);
        await using var db = await contexts.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var link = await db.Links.SingleOrDefaultAsync(l => l.TokenHash == hash);
        if (link is null || !await IsUsableAsync(db, link))
            return null;

        var person = await db.People.FindAsync(link.PersonId);
        if (person is null)
            return null;

        string? newKey = null;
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
            device.LastSeenAt = clock.GetUtcNow();
            // Persist the join even when the requested person matched the value we originally read.
            db.Entry(device).Property(d => d.PersonId).IsModified = true;
        }

        var purchase = link.PurchaseId is { } purchaseId ? await db.Purchases.FindAsync(purchaseId) : null;
        var build = link.BuildId is { } buildId ? await db.Builds.SingleOrDefaultAsync(b => b.Id == buildId) : null;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(person.Id, newKey, purchase?.PlanId ?? build?.PlanId, build?.Query, build?.Version);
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

    /// <summary>Closes every plan of a checkout that was refunded in full (ST-02). Repeats keep the original timestamps.</summary>
    public Task RefundOrderAsync(string stripeSessionId) => CloseAsync(stripeSessionId, p => p.RefundedAt);

    /// <summary>Closes every plan of a checkout whose slow payment failed (CR-15). False when it was already closed.</summary>
    public Task<bool> FailOrderAsync(string stripeSessionId) => CloseAsync(stripeSessionId, p => p.PaymentFailedAt);

    private async Task<bool> CloseAsync(string stripeSessionId, Expression<Func<Purchase, DateTimeOffset?>> closedAt)
    {
        await using var db = await contexts.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var now = clock.GetUtcNow();
        var closed = await db.Purchases.Open().Where(p => p.StripeSessionId == stripeSessionId)
            .ExecuteUpdateAsync(p => p.SetProperty(closedAt, now));
        await db.Links.Where(l => l.RevokedAt == null
                && db.Purchases.Any(p => p.Id == l.PurchaseId && p.StripeSessionId == stripeSessionId))
            .ExecuteUpdateAsync(l => l.SetProperty(row => row.RevokedAt, now));
        await transaction.CommitAsync();
        return closed > 0;
    }

    private static async Task<bool> IsUsableAsync(PlansDbContext db, Link link) =>
        link.RevokedAt is null && (link.PurchaseId is null ||
            await db.Purchases.Open().AnyAsync(p => p.Id == link.PurchaseId));

    internal static Uri Add(PlansDbContext db, long personId, Uri siteUrl, long? purchaseId = null, string? buildId = null)
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var url = new Uri(siteUrl, $"/unlock/{token}");
        db.Links.Add(new Link { TokenHash = Hash(token), PersonId = personId, PurchaseId = purchaseId, BuildId = buildId });
        return url;
    }

    private static byte[] Hash(string? token) => SHA256.HashData(Encoding.UTF8.GetBytes(token ?? ""));
}

/// <summary>Where an opened link leads: its plan, and a saved build's size.</summary>
public sealed record OpenedLink(long PersonId, string? DeviceKey, string? PlanId, string? Query, int? Version);

/// <summary><c>Query</c> holds a saved build's size; null for a purchase.</summary>
public sealed record RecoveryLink(string PlanId, int? Version, string Detail, Uri Url, string? Query = null);
