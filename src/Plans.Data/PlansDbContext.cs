using Microsoft.EntityFrameworkCore;
using Plans.Data.Reference;

namespace Plans.Data;

/// <summary>
/// The app's EF Core session with PostgreSQL: one <see cref="DbSet{TEntity}"/> per table, and
/// the table and column mappings in <c>Reference/*Configuration.cs</c>. Schema changes go through
/// migrations (<c>Migrations/</c>), applied at app start (PE-D16) and additive only (PE-D18).
/// </summary>
public sealed class PlansDbContext(DbContextOptions<PlansDbContext> options) : DbContext(options)
{
    public DbSet<ToteModel> ToteModels => Set<ToteModel>();

    public DbSet<LumberStock> LumberStock => Set<LumberStock>();

    public DbSet<LumberStockLength> LumberStockLengths => Set<LumberStockLength>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PlansDbContext).Assembly);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RejectReferenceRowChanges();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RejectReferenceRowChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    // PE-D12 / ST-07.AC5: reference rows are never updated or deleted by code. A correction is a
    // new row plus retiring the old one, in a migration (which doesn't go through SaveChanges).
    // This catches change-tracked saves only; set-based SQL is ruled out by ImmutabilityTests.
    private void RejectReferenceRowChanges()
    {
        var changed = ChangeTracker.Entries()
            .Where(e => e.Entity is IReferenceRow && e.State is EntityState.Modified or EntityState.Deleted)
            .Select(e => $"{e.Entity.GetType().Name} ({e.State})")
            .ToList();

        if (changed.Count > 0)
            throw new InvalidOperationException(
                "Reference rows are immutable (PE-D12) and can't be updated or deleted: " + string.Join(", ", changed)
                + ". Add a new row with a new id and retire the old one, in a migration.");
    }
}
