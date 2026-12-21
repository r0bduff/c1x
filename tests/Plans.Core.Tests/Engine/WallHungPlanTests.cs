using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Results;

namespace Plans.Core.Tests.Engine;

public class WallHungPlanTests
{
    private readonly TestWallHungPlan _plan = new();

    private (ConfigureResult Result, decimal[] Centres) Configure(params (string Key, string Value)[] values)
    {
        var raw = new RawInputs { Values = values.ToDictionary(pair => pair.Key, pair => pair.Value) };
        var engine = new PlanEngine(new PlanCatalog([_plan]), InMemoryReferenceDataProvider.Default());
        var result = engine.Configure(TestWallHungPlan.Id, null, raw);
        var (inputs, _) = InputNormalizer.Normalize(_plan.Schema, raw, CatalogOptions.Empty);
        return (result, WallInputs.StudCentres(inputs.GetNumber("width")!.Value, inputs).ToArray());
    }

    [Fact]
    public void CR32_AC1_ThreeStudsAllowTheBuildAndTheAnchorPassesTheSharedCheck()
    {
        var (configured, centres) = Configure();
        Assert.Equal("16", configured.Inputs["studSpacing"]);
        Assert.Equal("4", configured.Inputs["firstStud"]);
        Assert.False(configured.Inputs.ContainsKey("freeWall"));
        Assert.Equal([4m, 20m, 36m], centres);
        Assert.Empty(configured.Validation);
        Assert.Equal(ConfigureOutcome.Ok, configured.Outcome);
        Assert.Empty(PlanResultChecker.Check(configured.Result!, configured.Reference, configured.Plan));
    }

    [Fact]
    public void CR32_AC3_TheStudAtTheEdgeIsExcludedAndTheBuildIsBlocked()
    {
        var (result, centres) = Configure(("width", "30"), ("studSpacing", "24"), ("firstStud", "0"));
        Assert.Equal([24m], centres);
        Assert.Equal(ConfigureOutcome.Invalid, result.Outcome);
        Assert.Equal("STUDS_TOO_FEW", Assert.Single(result.Validation).Code);
    }

    [Fact]
    public void CR32_AC4_StudsAreCountedInBothDirectionsFromTheOffset()
    {
        var (_, centres) = Configure(("firstStud", "20"));
        Assert.Equal([4m, 20m, 36m], centres);
    }

    [Fact]
    public void CR32_Req2_StudsExactlyThreeQuartersOfAnInchFromBothEndsAreIncluded()
    {
        var (_, centres) = Configure(("width", "17.5"), ("firstStud", "0.75"));
        Assert.Equal([0.75m, 16.75m], centres);
    }

    [Theory]
    [InlineData(false, "Drive 4 screws into studs.", "anchoring step")]
    [InlineData(true, "Drive #10 x 3 in. structural screws into studs.", "Step 2: anchoring caption is missing a screw count")]
    [InlineData(true, "Drive #10 x 3 in. structural screws into 2 studs.", "Step 2: anchoring caption is missing a screw count")]
    [InlineData(true, "Drive #10 x 3-inch screws into studs.", "Step 2: anchoring caption is missing a screw count")]
    [InlineData(true, "Mark the studs (2 in all). Drive structural screws into them.", "Step 2: anchoring caption is missing a screw count")]
    [InlineData(true, "Drive structural screws into 2 total studs.", "Step 2: anchoring caption is missing a screw count")]
    [InlineData(true, "Drill pilot holes, two per stud.", "Step 2: anchoring caption is missing a screw count")]
    [InlineData(true, "Drill 2 pilot holes for screws into studs.", "Step 2: anchoring caption is missing a screw count")]
    [InlineData(true, "Drive 1/4 x 3 1/2\" flat-head structural screws into each of the 3 studs.", "Step 2: anchoring caption is missing a screw count")]
    [InlineData(true, "Drive 4 structural screws into the wall.", "Step 2: anchoring caption must say the screws go into studs")]
    public void CR32_AC6_TheSharedCheckNamesTheMissingAnchorDetails(bool anchor, string caption, string expected)
    {
        var (configured, _) = Configure();
        var result = configured.Result!;
        var changed = result with { Steps = [result.Steps[0], result.Steps[1] with { Anchor = anchor, Caption = caption }] };

        var problem = Assert.Single(PlanResultChecker.Check(changed, configured.Reference, configured.Plan));
        Assert.Contains(expected, problem.Message);
    }

    [Theory]
    [InlineData("Drive two 1/4 x 3 1/2\" flat-head structural screws into each stud.")]
    [InlineData("Drive 4 1/4 x 3 1/2\" flat-head structural screws into studs.")]
    [InlineData("Drive structural screws into studs, 2 per stud.")]
    [InlineData("Drive structural screws into each stud (two per stud).")]
    [InlineData("Drive structural screws into each of the 3 studs, two per stud.")]
    [InlineData("Drive structural screws (4 total) into studs.")]
    public void CR32_AC6_RecognizesScrewCountsWithSizesAndPerStudCounts(string caption)
    {
        var (configured, _) = Configure();
        var result = configured.Result!;
        var changed = result with { Steps = [result.Steps[0], result.Steps[1] with { Caption = caption }] };

        Assert.Empty(PlanResultChecker.Check(changed, configured.Reference, configured.Plan));
    }

    [Fact]
    public void CR32_AC7_AFloorStandingPlanNeedsNoAnchoringStep()
    {
        var plan = new TestShelfPlan { StepText = true };
        var engine = new PlanEngine(new PlanCatalog([plan]), InMemoryReferenceDataProvider.Default());
        var configured = engine.Configure(TestShelfPlan.Id, null, RawInputs.Empty);

        Assert.All(configured.Result!.Steps, step => Assert.False(step.Anchor));
        Assert.Empty(PlanResultChecker.Check(configured.Result, configured.Reference, configured.Plan));
    }

    [Fact]
    public void CR32_AC8_TheSharedCheckNamesEachFieldThatStatesAWeight()
    {
        var (configured, _) = Configure();
        var result = configured.Result!;
        var changed = result with
        {
            Steps = [result.Steps[0] with { Caption = "Holds 150 lb.", Caution = "Holds a 150-pound load." }, result.Steps[1]],
            Summary =
            [
                new SingleSummaryValue("capacity", "Holds 150 lb", true, 1m, SummaryUnit.Count),
                new TableSummaryValue("loads", "Loads", false, ["Value"], [[new TextCell("Holds 150 pounds")]]),
            ],
        };
        var identity = configured.Plan! with { Summary = "Holds 150 lbs." };

        var problems = PlanResultChecker.Check(changed, configured.Reference, identity);
        Assert.Equal(5, problems.Count);
        foreach (var field in new[] { "Plan summary", "Step 1 caption", "Step 1 caution", "Summary 'capacity'", "Summary 'loads'" })
            Assert.Contains(problems, problem => problem.Message.StartsWith(field, StringComparison.Ordinal));
    }
}
