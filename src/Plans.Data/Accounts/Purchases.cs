using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Plans.Data.Accounts;

/// <summary>Records finished checkouts and opens the purchase on the paying device (EP-Paid-Plans/ST-02).</summary>
public sealed class Purchases(IDbContextFactory<PlansDbContext> contexts, TimeProvider clock)
{
    /// <summary>Crockford base32, which already leaves out I, L, O and U (PA-D11).</summary>
    private const string OrderAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    /// <summary>The plans of the order this checkout made, in the order they were in the cart; empty when it made none.</summary>
    public async Task<IReadOnlyList<Purchase>> FindAsync(string stripeSessionId)
    {
        await using var db = await contexts.CreateDbContextAsync();
        return await db.Purchases.AsNoTracking().Where(p => p.StripeSessionId == stripeSessionId).OrderBy(p => p.Id).ToListAsync();
    }

    /// <summary>The number of the person's newest order that still opens the plan; null when none does.</summary>
    public async Task<string?> OpenOrderAsync(long personId, string planId)
    {
        await using var db = await contexts.CreateDbContextAsync();
        return await db.Purchases.Open()
            .Where(p => p.PersonId == personId && p.PlanId == planId)
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .Select(p => p.OrderNumber).FirstOrDefaultAsync();
    }

    /// <summary>
    /// Saves one purchase per plan and their emailed links together, so a failure leaves none and Stripe's retry starts
    /// clean. Null when the session is already recorded.
    /// </summary>
    public async Task<IReadOnlyList<(Purchase Purchase, Uri Link)>?> RecordAsync(
        Person person, string stripeSessionId, IReadOnlyList<(string PlanId, int AmountCents)> plans, string email,
        string currency, Uri siteUrl)
    {
        for (var attempt = 1; ; attempt++)
        {
            if ((await FindAsync(stripeSessionId)).Count > 0)
                return null;

            await using var db = await contexts.CreateDbContextAsync();
            var orderNumber = "C1X-" + RandomNumberGenerator.GetString(OrderAlphabet, 6);
            if (await db.Purchases.AnyAsync(p => p.OrderNumber == orderNumber))
                continue;

            await using var transaction = await db.Database.BeginTransactionAsync();
            var now = clock.GetUtcNow();
            var purchases = plans.Select(plan => new Purchase
            {
                OrderNumber = orderNumber, PersonId = person.Id, PlanId = plan.PlanId, Email = email,
                AmountCents = plan.AmountCents, Currency = currency, StripeSessionId = stripeSessionId, CreatedAt = now,
            }).ToArray();
            db.Purchases.AddRange(purchases);
            try
            {
                await db.SaveChangesAsync();
            }
            // Another delivery of the same event: look again.
            catch (DbUpdateException e) when (attempt < 5
                && e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                continue;
            }

            var recorded = purchases
                .Select(purchase => (purchase, Links.Add(db, person.Id, siteUrl, purchaseId: purchase.Id))).ToArray();
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return recorded;
        }
    }

    /// <summary>
    /// Gives the device (a new one when the key is unknown) these purchases and nothing else of the buyer's (PA-D25);
    /// returns the key only if new.
    /// </summary>
    public async Task<string?> GrantAsync(long[] purchaseIds, string? deviceKey)
    {
        await using var db = await contexts.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var newKey = await Devices.FindAsync(db, deviceKey) is null ? Devices.Add(db, personId: null) : null;
        await db.SaveChangesAsync();
        var device = await Devices.FindAsync(db, newKey ?? deviceKey);
        // The page may claim twice at once, so a grant already there is not an error.
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO device_purchases (device_id, purchase_id) SELECT {device!.Id}, unnest({purchaseIds}) ON CONFLICT DO NOTHING");
        await transaction.CommitAsync();
        return newKey;
    }
}
