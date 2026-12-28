using Microsoft.EntityFrameworkCore;
using Plans.Data.Accounts;
using Plans.Data.Reference;

namespace Plans.Data;

/// <summary>
/// The app's EF Core session with PostgreSQL: one <see cref="DbSet{TEntity}"/> per table, and
/// the table and column mappings in <c>Reference/*Configuration.cs</c> and <c>Accounts/</c>. Schema changes go through
/// migrations (<c>Migrations/</c>), applied at app start (PE-D16) and additive only (PE-D18).
/// </summary>
public sealed class PlansDbContext(DbContextOptions<PlansDbContext> options) : DbContext(options)
{
    public DbSet<ToteModel> ToteModels => Set<ToteModel>();

    public DbSet<LumberStock> LumberStock => Set<LumberStock>();

    public DbSet<LumberStockLength> LumberStockLengths => Set<LumberStockLength>();

    public DbSet<HardwareProduct> HardwareProducts => Set<HardwareProduct>();

    public DbSet<Person> People => Set<Person>();

    public DbSet<Device> Devices => Set<Device>();

    public DbSet<Purchase> Purchases => Set<Purchase>();

    public DbSet<DevicePurchase> DevicePurchases => Set<DevicePurchase>();

    public DbSet<Link> Links => Set<Link>();
    public DbSet<SavedBuild> Builds => Set<SavedBuild>();
    public DbSet<SharedBuild> SharedBuilds => Set<SharedBuild>();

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
    // A length may only be added together with its (new) stock: adding one to an existing stock
    // would change that stock's lengths under saved builds.
    private void RejectReferenceRowChanges()
    {
        var entries = ChangeTracker.Entries().Where(e => e.Entity is IReferenceRow).ToList();
        var newStockIds = entries
            .Where(e => e.State == EntityState.Added && e.Entity is LumberStock)
            .Select(e => ((LumberStock)e.Entity).Id)
            .ToHashSet(StringComparer.Ordinal);

        var changed = entries
            .Where(e => e.State is EntityState.Modified or EntityState.Deleted
                || (e.State == EntityState.Added && e.Entity is LumberStockLength length && !newStockIds.Contains(length.StockId)))
            .Select(e => $"{e.Entity.GetType().Name} ({e.State})")
            .ToList();

        if (changed.Count > 0)
            throw new InvalidOperationException(
                "Reference rows are immutable (PE-D12) and can't be updated, deleted or given new lengths: "
                + string.Join(", ", changed) + ". Add a new row with a new id and retire the old one, in a migration.");
    }
}
