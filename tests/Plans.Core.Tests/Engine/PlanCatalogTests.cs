using Plans.Core.Engine;
using Plans.Core.Inputs;

namespace Plans.Core.Tests.Engine;

/// <summary>EP-Plan-Engine/ST-05 Req 1 and 4, AC1–AC3: identity and the plan catalog.</summary>
public class PlanCatalogTests
{
    [Fact]
    public void ST05_AC1_ListReturnsTheRegisteredPlanOnceWithItsIdentity()
    {
        var catalog = new PlanCatalog([new TestShelfPlan()]);

        var plan = Assert.Single(catalog.List());
        Assert.Equal("test-shelf", plan.Identity.Id);
        Assert.Equal(1, plan.Identity.Version);
        Assert.Equal("Test shelf", plan.Identity.Name);
        Assert.Equal(PlanStatus.Live, plan.Identity.Status);
        Assert.Equal(PlanAccess.Free, plan.Identity.Access);
        Assert.Equal("Test", plan.Identity.Category);
    }

    [Fact]
    public void ST05_Req1_IdentityToStringIsIdAtVersion() =>
        Assert.Equal("test-shelf@1", new TestShelfPlan().Identity.ToString());

    [Fact]
    public void ST05_AC2_GetWithoutAVersionReturnsTheLatest()
    {
        // Registered newest first on purpose: "latest" is the highest version, not the last registered.
        var catalog = new PlanCatalog([new TestShelfPlan(version: 2), new TestShelfPlan(version: 1)]);

        Assert.Equal(2, catalog.Get("test-shelf")!.Identity.Version);
        Assert.Equal(1, catalog.Get("test-shelf", 1)!.Identity.Version);
        Assert.Equal(2, catalog.Get("test-shelf", 2)!.Identity.Version);
        Assert.Equal(2, Assert.Single(catalog.List()).Identity.Version);
    }

    [Fact]
    public void ST05_AC2_LatestIsTheHighestVersionWhateverTheRegistrationOrder()
    {
        var catalog = new PlanCatalog([new TestShelfPlan(1), new TestShelfPlan(3), new TestShelfPlan(2)]);

        Assert.Equal(3, catalog.Get("test-shelf")!.Identity.Version);
    }

    [Fact]
    public void ST05_Req4_ListHasTheLatestOfEachPlanOrderedById()
    {
        var catalog = new PlanCatalog(
            [new StubPlan("zebra-rack", 1), new TestShelfPlan(1), new StubPlan("alpha-bin", 2), new StubPlan("alpha-bin", 1), new TestShelfPlan(2)],
            showUnreleased: true);

        Assert.Equal(["alpha-bin@2", "test-shelf@2", "zebra-rack@1"], catalog.List().Select(p => p.Identity.ToString()));
    }

    [Fact]
    public void ST05_Req4_MissingPlanOrVersionIsNull()
    {
        var catalog = new PlanCatalog([new TestShelfPlan()]);

        Assert.Null(catalog.Get("no-such-plan"));
        Assert.Null(catalog.Get("no-such-plan", 1));
        Assert.Null(catalog.Get("test-shelf", 2));
        Assert.Null(catalog.Get("test-shelf", 0));
        Assert.Null(catalog.Get("Test-Shelf"));   // ids are exact, case-sensitive
    }

    [Fact]
    public void ST05_Req4_AnEmptyCatalogListsNothing()
    {
        var catalog = new PlanCatalog([]);

        Assert.Empty(catalog.List());
        Assert.Null(catalog.Get("test-shelf"));
    }

    [Fact]
    public void ST05_AC3_DuplicateIdAndVersionFailsNamingThePlan()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            new PlanCatalog([new TestShelfPlan(1), new TestShelfPlan(2), new TestShelfPlan(1)]));

        Assert.Contains("test-shelf@1", error.Message);
        Assert.Contains("more than once", error.Message);
        Assert.DoesNotContain("test-shelf@2", error.Message);
    }

    [Fact]
    public void ST05_AC3_SchemaFailingItsSelfCheckFailsNamingThePlanAndProblem()
    {
        var broken = new InputSchema(
        [
            new NumberInput
            {
                Key = "width", Label = "Width", Group = "Size", Order = 1,
                Unit = NumberUnit.Inches, Min = 48, Max = 12, Step = 0.5m, Default = 30,
            },
        ]);

        var error = Assert.Throws<InvalidOperationException>(() =>
            new PlanCatalog([new TestShelfPlan(), new StubPlan("broken-plan", 1, broken)]));

        Assert.Contains("broken-plan@1", error.Message);
        Assert.Contains("width", error.Message);
        Assert.Contains("Min (48) is greater than Max (12)", error.Message);
        Assert.DoesNotContain("test-shelf", error.Message);
    }

    [Fact]
    public void CR13_AC7_AnInputCalledVersionFailsRegistrationNamingThePlan()
    {
        var reserved = new InputSchema([new BoolInput { Key = "version", Label = "x", Group = "g", Order = 1, Default = false }]);

        var error = Assert.Throws<InvalidOperationException>(() => new PlanCatalog([new StubPlan("a-plan", 1, reserved)]));

        Assert.Contains("a-plan@1: input \"version\"", error.Message);
    }

    [Fact]
    public void ST05_AC3_EveryProblemIsReportedAtOnce()
    {
        var broken = new InputSchema([new BoolInput { Key = "Bad Key", Label = "x", Group = "g", Order = 1, Default = false }]);

        var error = Assert.Throws<InvalidOperationException>(() =>
            new PlanCatalog([new StubPlan("a-plan", 1), new StubPlan("a-plan", 1), new StubPlan("b-plan", 1, broken)]));

        Assert.Contains("a-plan@1", error.Message);
        Assert.Contains("b-plan@1", error.Message);
        Assert.Contains("Bad Key", error.Message);
    }

    [Theory]
    [InlineData("Test-Shelf")]
    [InlineData("test_shelf")]
    [InlineData("test--shelf")]
    [InlineData("-test")]
    [InlineData("test-")]
    [InlineData("1test")]
    [InlineData("")]
    public void ST05_Req1_IdThatIsNotKebabCaseFailsRegistration(string id)
    {
        var error = Assert.Throws<InvalidOperationException>(() => new PlanCatalog([new StubPlan(id, 1)]));

        Assert.Contains($"{id}@1", error.Message);
        Assert.Contains("kebab-case", error.Message);
    }

    [Theory]
    [InlineData("shelf")]
    [InlineData("tote-wall")]
    [InlineData("tote-wall-2")]
    public void ST05_Req1_KebabCaseIdsAreAccepted(string id) =>
        Assert.NotNull(new PlanCatalog([new StubPlan(id, 1)], showUnreleased: true).Get(id));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ST05_Req1_VersionBelowOneFailsRegistration(int version)
    {
        var error = Assert.Throws<InvalidOperationException>(() => new PlanCatalog([new StubPlan("shelf", version)]));

        Assert.Contains($"shelf@{version}", error.Message);
        Assert.Contains("Version", error.Message);
    }

    [Fact]
    public void ST05_Req2_BadStockIdsFailRegistration()
    {
        // Review fix: otherwise the plan starts and then fails every configure call.
        var plan = new StubPlan("shelf", 1) { StockIds = ["2x4", null!, " ", "2x4"] };

        var error = Assert.Throws<InvalidOperationException>(() => new PlanCatalog([plan]));

        Assert.Contains("shelf@1", error.Message);
        Assert.Contains("StockIds has an empty entry", error.Message);
        Assert.Contains("StockIds lists \"2x4\" more than once", error.Message);
    }

    [Fact]
    public void ST05_AC3_NullSchemaAndNullStockIdsAreBothReported()
    {
        var plan = new StubPlan("shelf", 1) { Schema = null!, StockIds = null! };

        var error = Assert.Throws<InvalidOperationException>(() => new PlanCatalog([plan]));

        Assert.Contains("Schema is null", error.Message);
        Assert.Contains("StockIds is null", error.Message);
    }

    [Theory]
    [InlineData("", "Test")]
    [InlineData(" ", "Test")]
    [InlineData(null, "Test")]
    [InlineData("Shelf", "")]
    [InlineData("Shelf", null)]
    public void ST05_Req1_BlankNameOrCategoryFailsRegistration(string? name, string? category)
    {
        var stub = new StubPlan("shelf", 1);
        var broken = new StubPlan("shelf", 1) { Identity = stub.Identity with { Name = name!, Category = category! } };

        var error = Assert.Throws<InvalidOperationException>(() => new PlanCatalog([broken]));

        Assert.Contains("shelf@1", error.Message);
        Assert.Contains(name is null or "" or " " ? "Name" : "Category", error.Message);
    }

    [Fact]
    public void ST05_Req4_CatalogRefToAnUnsupportedCatalogFailsRegistration()
    {
        var schema = new InputSchema(
        [
            new CatalogRefInput { Key = "bin", Label = "Bin", Group = "g", Order = 1, Catalog = "bins", Default = "small" },
        ]);

        var error = Assert.Throws<InvalidOperationException>(() => new PlanCatalog([new StubPlan("bin-wall", 1, schema)]));

        Assert.Contains("bin-wall@1", error.Message);
        Assert.Contains("\"bins\"", error.Message);
    }

    [Fact]
    public void ST05_Req4_CatalogRefInsideAGroupIsCheckedToo()
    {
        var schema = new InputSchema(
        [
            new RepeatingGroupInput
            {
                Key = "rows", Label = "Rows", Group = "g", Order = 1, MaxItems = 2, DefaultItems = 1,
                Items = [new CatalogRefInput { Key = "bin", Label = "Bin", Group = "g", Order = 1, Catalog = "bins", Default = "small" }],
            },
        ]);

        var error = Assert.Throws<InvalidOperationException>(() => new PlanCatalog([new StubPlan("bin-wall", 1, schema)]));

        Assert.Contains("rows[].bin", error.Message);
    }
}
