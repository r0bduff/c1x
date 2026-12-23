using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Plans.Data.Accounts;

/// <summary>Records finished checkouts and opens the purchase on the paying device (EP-Paid-Plans/ST-02).</summary>
public sealed class Purchases(IDbContextFactory<PlansDbContext> contexts, TimeProvider clock)
{
    /// <summary>Crockford base32, which already leaves out I, L, O and U (PA-D11).</summary>
    private const string OrderAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    public async Task<Purchase?> FindAsync(string stripeSessionId)
    {
        await using var db = await contexts.CreateDbContextAsync();
        return await db.Purchases.AsNoTracking().SingleOrDefaultAsync(p => p.StripeSessionId == stripeSessionId);
    }

    /// <summary>The number of the person's newest order that still opens the plan; null when none does.</summary>
    public async Task<string?> OpenOrderAsync(long personId, string planId)
    {
        await using var db = await contexts.CreateDbContextAsync();
        return await db.Purchases
            .Where(p => p.PersonId == personId && p.PlanId == planId && p.RefundedAt == null && p.PaymentFailedAt == null)
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .Select(p => p.OrderNumber).FirstOrDefaultAsync();
    }

    /// <summary>
    /// Saves the purchase and its emailed link together, so a failure leaves neither and Stripe's retry starts clean.
    /// Null when the session is already recorded.
    /// </summary>
    public async Task<(Purchase Purchase, Uri Link)?> RecordAsync(
        Person person, string stripeSessionId, string planId, string email, int amountCents, string currency, Uri siteUrl)
    {
        for (var attempt = 1; ; attempt++)
        {
            if (await FindAsync(stripeSessionId) is not null)
                return null;

            await using var db = await contexts.CreateDbContextAsync();
            await using var transaction = await db.Database.BeginTransactionAsync();
            var purchase = new Purchase
            {
                OrderNumber = "C1X-" + RandomNumberGenerator.GetString(OrderAlphabet, 6), PersonId = person.Id,
                PlanId = planId, Email = email, AmountCents = amountCents, Currency = currency,
                StripeSessionId = stripeSessionId, CreatedAt = clock.GetUtcNow(),
            };
            db.Purchases.Add(purchase);
            try
            {
                await db.SaveChangesAsync();
            }
            // Another delivery of the same event, or an order number already used: look again.
            catch (DbUpdateException e) when (attempt < 5
                && e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                continue;
            }

            var link = Links.Add(db, person.Id, siteUrl, purchaseId: purchase.Id);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return (purchase, link);
        }
    }

    /// <summary>
    /// Gives the device (a new one when the key is unknown) this purchase and nothing else of the buyer's (PA-D25);
    /// returns the key only if new.
    /// </summary>
    public async Task<string?> GrantAsync(long purchaseId, string? deviceKey)
    {
        await using var db = await contexts.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var newKey = await Devices.FindAsync(db, deviceKey) is null ? Devices.Add(db, personId: null) : null;
        await db.SaveChangesAsync();
        var device = await Devices.FindAsync(db, newKey ?? deviceKey);
        // The page may claim twice at once, so a grant already there is not an error.
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO device_purchases (device_id, purchase_id) VALUES ({device!.Id}, {purchaseId}) ON CONFLICT DO NOTHING");
        await transaction.CommitAsync();
        return newKey;
    }
}
