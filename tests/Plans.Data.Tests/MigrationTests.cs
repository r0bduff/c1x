using Microsoft.EntityFrameworkCore;

namespace Plans.Data.Tests;

/// <summary>ST-07 Req 8: the committed migrations describe exactly the current model.</summary>
public class MigrationTests
{
    [Fact]
    public void ST07_Req8_TheModelHasNoChangesMissingAMigration()
    {
        // Compares the entity model with the migrations' snapshot; no database is needed. Fails
        // when an entity or mapping changes without `dotnet ef migrations add`, which would
        // otherwise leave production's schema behind the code.
        using var db = new PlansDbContext(
            new DbContextOptionsBuilder<PlansDbContext>().UseNpgsql("Host=unused.invalid;Database=none").Options);

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public void ST07_Req8_MigrationsAreAppliedInOrder()
    {
        using var db = new PlansDbContext(
            new DbContextOptionsBuilder<PlansDbContext>().UseNpgsql("Host=unused.invalid;Database=none").Options);

        Assert.Equal(["InitialReferenceData", "SheetStock", "AddMoreTotePresets", "ShoppingPrices", "TotePresetPrices", "ZeroSixStock", "PeopleAndPurchases", "UnlockLinks", "DevicePurchases", "PaymentFailed", "OneBuildPerPlan", "SharedBuilds", "WorkbenchVersionTwo", "StoreCheckedPrices", "SeveralPlansPerOrder", "HalfSheetPlywood"], db.Database.GetMigrations().Select(m => m[(m.IndexOf('_') + 1)..]));
    }
}
