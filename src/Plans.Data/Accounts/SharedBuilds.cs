using Microsoft.EntityFrameworkCore;

namespace Plans.Data.Accounts;

/// <summary>A plan someone has shown us built, and the discount code it earned (EP-Site-Shell/ST-18, SS-D24).</summary>
public sealed class SharedBuild
{
    public long Id { get; set; }

    public long PersonId { get; set; }

    public required string PlanId { get; set; }

    /// <summary>Null until Stripe has made it. Never logged.</summary>
    public string? Code { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Null until the photos have reached support: a row without it is a try that can be finished.</summary>
    public DateTimeOffset? SentAt { get; set; }
}

public enum ShareOutcome
{
    Sent,
    AlreadySent,
    Failed,
}

/// <summary>Who has shown us which plan: one code per person per plan (EP-Site-Shell/ST-18).</summary>
public sealed class SharedBuilds(IDbContextFactory<PlansDbContext> contexts, TimeProvider clock)
{
    /// <summary>Which of these people's plans have been sent.</summary>
    public async Task<IReadOnlySet<(long PersonId, string PlanId)>> SentAsync(IEnumerable<long> personIds)
    {
        var ids = personIds.Distinct().ToArray();
        if (ids.Length == 0)
            return new HashSet<(long, string)>();

        await using var db = await contexts.CreateDbContextAsync();
        var rows = await db.SharedBuilds.AsNoTracking()
            .Where(s => ids.Contains(s.PersonId) && s.SentAt != null).ToListAsync();
        return rows.Select(s => (s.PersonId, s.PlanId)).ToHashSet();
    }

    /// <summary>
    /// Makes the code (or takes an earlier try's), sends, and marks it sent. A second send at the same moment waits for
    /// the first, then sees what it did.
    /// </summary>
    /// <param name="makeCode">Given a key that is the same on every try for this row; null when no code was made.</param>
    /// <param name="send">Given the code; false when it didn't go.</param>
    public async Task<ShareOutcome> SendOnceAsync(
        long personId, string planId, Func<string, Task<string?>> makeCode, Func<string, Task<bool>> send)
    {
        await using var db = await contexts.CreateDbContextAsync();
        // Longer than the slowest first send: four Stripe calls and one email.
        db.Database.SetCommandTimeout(TimeSpan.FromMinutes(2));
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO shared_builds (person_id, plan_id) VALUES ({personId}, {planId}) ON CONFLICT DO NOTHING");

        await using var transaction = await db.Database.BeginTransactionAsync();
        var row = (await db.SharedBuilds
            .FromSql($"SELECT * FROM shared_builds WHERE person_id = {personId} AND plan_id = {planId} FOR UPDATE")
            .ToListAsync()).Single();
        if (row.SentAt is not null)
            return ShareOutcome.AlreadySent;

        // The time too: a reset database hands out the same ids again, and Stripe would answer with the old code.
        row.Code ??= await makeCode($"build-code-{row.Id}-{row.CreatedAt.ToUnixTimeMilliseconds()}");
        if (row.Code is not null && await send(row.Code))
            row.SentAt = clock.GetUtcNow();

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return row.SentAt is null ? ShareOutcome.Failed : ShareOutcome.Sent;
    }
}
