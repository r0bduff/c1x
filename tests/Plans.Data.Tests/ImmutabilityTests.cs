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
    // Anything in EF that writes an update or delete: change-tracked or set-based.
    [GeneratedRegex(@"\.(Update|UpdateRange|Remove|RemoveRange|ExecuteUpdate|ExecuteUpdateAsync|ExecuteDelete|ExecuteDeleteAsync|Attach|AttachRange)\s*\(|\b(UPDATE|DELETE)\s+(FROM\s+)?""?(tote_models|lumber_stock|lumber_stock_lengths)\b", RegexOptions.IgnoreCase)]
    private static partial Regex UpdateOrDelete();

    [Fact]
    public void ST07_AC5_DataSourceHasNoUpdateOrDeleteOfReferenceRows()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "DataSource");
        var files = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
            // Migrations are generated, and a future correction migration may retire a row
            // (an update, by design: "retired = true on the old row, both in a migration").
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "Migrations" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(files);
        Assert.All(files, f => Assert.DoesNotMatch(UpdateOrDelete(), File.ReadAllText(f)));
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

    // The refusal happens before EF talks to the database, so no server is needed.
    private static PlansDbContext OfflineContext() =>
        new(new DbContextOptionsBuilder<PlansDbContext>().UseNpgsql("Host=unused.invalid;Database=none").Options);
}
