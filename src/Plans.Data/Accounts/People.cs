using System.Globalization;
using System.Net.Mail;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Plans.Data.Accounts;

/// <summary>Finds, creates and deletes people (EP-Paid-Plans/ST-01 Req 2, PA-D13, PA-D21).</summary>
public sealed class People(IDbContextFactory<PlansDbContext> contexts)
{
    public const int MaxEmailLength = 254;

    /// <summary>
    /// Trimmed and lowercased, nothing else; null unless it is one <c>@</c> with text on both sides and a dot after it,
    /// at most <see cref="MaxEmailLength"/> characters, and all of it is the address the mail sender reads.
    /// </summary>
    public static string? NormalizeEmail(string? email)
    {
        var normal = email?.Trim().ToLowerInvariant();
        if (normal is null || normal.Length > MaxEmailLength || normal.Contains('\0'))
            return null;

        // "a1<name@example.com>" is a display name to the mail sender, which delivers to name@example.com (DF-011).
        // A quoted name ("n\ame"@example.com) or a dot at the end reaches the same mailbox as the plain address.
        if (!MailAddress.TryCreate(normal, out var read) || read.Address != normal
            || normal.Contains('"') || normal.EndsWith('.') || !IsOneSpelling(read.Host))
            return null;

        var parts = normal.Split('@');
        return parts.Length == 2 && parts[0].Length > 0 && parts[1].Contains('.') ? normal : null;
    }

    /// <summary>False for a domain the mail sender turns into another one, such as wide letters or a hidden hyphen (DF-011).</summary>
    private static bool IsOneSpelling(string host)
    {
        if (Ascii.IsValid(host))
            return true;

        try
        {
            var idn = new IdnMapping();
            return idn.GetUnicode(idn.GetAscii(host)) == host;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public async Task<Person?> FindAsync(long personId)
    {
        await using var db = await contexts.CreateDbContextAsync();
        return await db.People.FindAsync(personId);
    }

    /// <summary>The person for this email, created if new; null when it isn't an email address.</summary>
    public async Task<Person?> FindOrCreateAsync(string? email)
    {
        if (NormalizeEmail(email) is not { } normal)
            return null;

        await using var db = await contexts.CreateDbContextAsync();
        if (await db.People.SingleOrDefaultAsync(p => p.Email == normal) is { } found)
            return found;

        var person = new Person { Email = normal };
        db.People.Add(person);
        try
        {
            await db.SaveChangesAsync();
            return person;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another request created it first.
            db.ChangeTracker.Clear();
            return await db.People.SingleAsync(p => p.Email == normal);
        }
    }

    /// <summary>
    /// Deletes a person with their devices, links and shared builds (the database cascades); their purchases keep the order with the
    /// email and person removed. Saves once, so it all happens or none of it does.
    /// </summary>
    public async Task DeleteAsync(long personId)
    {
        await using var db = await contexts.CreateDbContextAsync();
        if (await db.People.FindAsync(personId) is not { } person)
            return;

        // Devices that only paid aren't joined to the person, so they don't cascade away: end their access too.
        db.DevicePurchases.RemoveRange(await db.DevicePurchases
            .Where(g => db.Purchases.Any(p => p.Id == g.PurchaseId && p.PersonId == personId)).ToListAsync());

        foreach (var purchase in await db.Purchases.Where(p => p.PersonId == personId).ToListAsync())
            (purchase.PersonId, purchase.Email) = (null, null);

        db.People.Remove(person);
        await db.SaveChangesAsync();
    }
}
