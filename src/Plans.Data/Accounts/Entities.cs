namespace Plans.Data.Accounts;

/// <summary>One person per email (PA-D13): everything an address bought or saved hangs off this row.</summary>
public sealed class Person
{
    public long Id { get; set; }

    /// <summary>Normalized: see <see cref="People.NormalizeEmail"/>.</summary>
    public required string Email { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>A browser holding a device key (PA-D17); only the key's hash is kept.</summary>
public sealed class Device
{
    public long Id { get; set; }

    public required byte[] KeyHash { get; set; }

    /// <summary>Null until an email is confirmed: the device may still have saved a build or paid (PA-D25).</summary>
    public long? PersonId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset LastSeenAt { get; set; }
}

/// <summary>One plan of an order; an order's plans share its number and checkout (PA-D34). It outlives its person, with the email removed (PA-D21).</summary>
public sealed class Purchase
{
    public long Id { get; set; }

    public required string OrderNumber { get; set; }

    public long? PersonId { get; set; }

    public required string PlanId { get; set; }

    /// <summary>As typed at checkout; null once the person is deleted.</summary>
    public string? Email { get; set; }

    /// <summary>What Stripe charged for this plan, after any discount.</summary>
    public required int AmountCents { get; set; }

    public required string Currency { get; set; }

    public required string StripeSessionId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? RefundedAt { get; set; }

    /// <summary>When a slow payment, opened before it cleared, failed (PA-D28). Closes the purchase as a refund does.</summary>
    public DateTimeOffset? PaymentFailedAt { get; set; }

    /// <summary>Whether it still opens its plan (PA-D18, PA-D28). In a query use <see cref="OpenPurchases"/>.</summary>
    public bool IsOpen => RefundedAt is null && PaymentFailedAt is null;
}

public static class OpenPurchases
{
    /// <summary><see cref="Purchase.IsOpen"/> as a query. The raw SQL in <see cref="Links"/> spells the same rule out: change them together.</summary>
    public static IQueryable<Purchase> Open(this IQueryable<Purchase> purchases) =>
        purchases.Where(p => p.RefundedAt == null && p.PaymentFailedAt == null);
}

/// <summary>One purchase a device may open without being joined to its buyer: what claim gives (PA-D25).</summary>
public sealed class DevicePurchase
{
    public long DeviceId { get; set; }

    public long PurchaseId { get; set; }
}

/// <summary>An emailed link (ST-07); only the token's hash is kept.</summary>
public sealed class Link
{
    public long Id { get; set; }

    public required byte[] TokenHash { get; set; }

    public required long PersonId { get; set; }

    public long? PurchaseId { get; set; }
    public string? BuildId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    // The three below are unused since PA-D33; drop them with the next migration that touches links.
    public int WrongTries { get; set; }
    public DateTimeOffset[] WrongAttemptTimes { get; set; } = [];

    public DateTimeOffset? LockedUntil { get; set; }
}
