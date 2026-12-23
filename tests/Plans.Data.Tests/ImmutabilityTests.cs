using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Plans.Data.Reference;

namespace Plans.Data.Tests;

/// <summary>
/// ST-07.AC5: Plans.Data has no method that updates or deletes tote or stock rows (PE-D12).
/// Proven two ways: the source contains no update/delete calls, and the DbContext refuses to save
/// one even if someone writes it later. The database-backed check is in
/// <see cref="ReferenceDatabaseTests"/>.
/// </summary>
public partial class ImmutabilityTests
{
    // Anything in EF that writes an update or delete: change-tracked, set-based, or raw SQL
    // (ExecuteSql* runs non-query SQL, which can't be checked for the table it touches).
    [GeneratedRegex(@"\.(Update|UpdateRange|Remove|RemoveRange|ExecuteUpdate|ExecuteUpdateAsync|ExecuteDelete|ExecuteDeleteAsync|Attach|AttachRange|ExecuteSql\w*)\s*\(|\b(UPDATE|DELETE)\s+(FROM\s+)?""?(tote_models|lumber_stock|lumber_stock_lengths)\b", RegexOptions.IgnoreCase)]
    private static partial Regex UpdateOrDelete();

    [Fact]
    public void ST07_AC5_DataSourceHasNoUpdateOrDeleteOfReferenceRows()
    {
        var root = Path.Combine(RepoRoot(), "src", "Plans.Data");
        var files = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
            // Migrations are generated, and a future correction migration may retire a row
            // (an update, by design: "retired = true on the old row, both in a migration").
            .Select(f => Path.GetRelativePath(root, f))
            .Where(f => !f.StartsWith("Migrations" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                // People, devices and purchases change and get deleted by design; checked below.
                && !f.StartsWith("Accounts" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                && !f.StartsWith("obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                && !f.StartsWith("bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Select(f => Path.Combine(root, f))
            .ToList();

        Assert.NotEmpty(files);
        Assert.All(files, f => Assert.DoesNotMatch(UpdateOrDelete(), File.ReadAllText(f)));

        // What may update and delete never names a reference table.
        var accounts = Directory.GetFiles(Path.Combine(root, "Accounts"), "*.cs");
        Assert.NotEmpty(accounts);
        Assert.All(accounts, f => Assert.DoesNotMatch("ToteModel|LumberStock|HardwareProduct|tote_models|lumber_stock|hardware_products", File.ReadAllText(f)));
    }

    [Fact]
    public void ST07_AC5_ReferenceRowPropertiesHaveNoPublicSetters()
    {
        // init-only setters compile to a setter marked with IsExternalInit; plain `set` does not.
        var settable = typeof(IReferenceRow).Assembly.GetTypes()
            .Where(t => typeof(IReferenceRow).IsAssignableFrom(t) && !t.IsInterface)
            .SelectMany(t => t.GetProperties())
            .Where(p => p.SetMethod is { IsPublic: true } set
                && !set.ReturnParameter.GetRequiredCustomModifiers().Any(m => m.Name == "IsExternalInit"))
            .Select(p => $"{p.DeclaringType!.Name}.{p.Name}");

        Assert.Empty(settable);
    }

    [Fact]
    public void ST07_AC5_AStocksLengthsCannotBeAddedTo()
    {
        // An added length would be saved as a new row, changing an existing stock's lengths.
        var type = typeof(LumberStock).GetProperty(nameof(LumberStock.Lengths))!.PropertyType;

        Assert.False(typeof(ICollection<LumberStockLength>).IsAssignableFrom(type), type.Name);
    }

    [Fact]
    public void ST07_AC5_AddingALengthToAnExistingStockIsRefused()
    {
        using var db = OfflineContext();
        db.Add(new LumberStockLength { StockId = "2x4", Length = 48m });

        var error = Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        Assert.Contains("immutable", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ST07_AC5_ANewStockMayBeAddedWithItsLengths()
    {
        using var db = OfflineContext();
        db.Add(TestRows.Stock("2x6", false, 96m, 120m));

        // Passes the guard, then fails only because there's no database behind this context.
        var error = Record.Exception(() => db.SaveChanges());
        Assert.DoesNotContain("immutable", error?.ToString() ?? "", StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(EntityState.Modified)]
    [InlineData(EntityState.Deleted)]
    public void ST07_AC5_SavingAnUpdatedOrDeletedToteIsRefused(EntityState state)
    {
        using var db = OfflineContext();
        db.Entry(TestRows.Tote("greenmade-27")).State = state;

        var error = Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        Assert.Contains("immutable", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ToteModel", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(EntityState.Modified)]
    [InlineData(EntityState.Deleted)]
    public async Task ST07_AC5_SavingAnUpdatedOrDeletedStockOrLengthIsRefused(EntityState state)
    {
        await using (var db = OfflineContext())
        {
            db.Entry(TestRows.Stock("2x4")).State = state;
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            Assert.Contains("immutable", error.Message, StringComparison.OrdinalIgnoreCase);
        }

        await using (var db = OfflineContext())
        {
            db.Entry(new LumberStockLength { StockId = "2x4", Length = 96m }).State = state;
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            Assert.Contains("immutable", error.Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    // Found from the test's bin folder, so the scan reads today's source, not a stale copy.
    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Plans.sln")))
                return dir.FullName;
        throw new InvalidOperationException("Plans.sln not found above " + AppContext.BaseDirectory);
    }

    // The refusal happens before EF talks to the database, so no server is needed.
    private static PlansDbContext OfflineContext() =>
        new(new DbContextOptionsBuilder<PlansDbContext>().UseNpgsql("Host=unused.invalid;Database=none").Options);
}
