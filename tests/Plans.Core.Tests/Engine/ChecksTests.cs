using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Results;

namespace Plans.Core.Tests.Engine;

/// <summary>EP-Plan-Engine/CR-16: the configure result lists every check, passed or not.</summary>
public class ChecksTests
{
    private static ConfigureResult Configure(IPlanGenerator plan) =>
        new PlanEngine(new PlanCatalog([plan]), InMemoryReferenceDataProvider.Default())
            .Configure(plan.Identity.Id, null, RawInputs.Empty);

    private static ChecksPlan PassingOnly() => new() { Checks = [ChecksPlan.Ok] };

    [Fact]
    public void CR16_AC1_ChecksAreReturnedInThePlansOrderWithTheirStatusTitleAndDetail()
    {
        var result = Configure(new ChecksPlan());

        Assert.Equal(["SHELF_LEVEL", "SHELF_SAG", "SHELF_TOO_WIDE"], result.Checks.Select(c => c.Code));
        Assert.Equal([CheckStatus.Ok, CheckStatus.Warn, CheckStatus.Fail], result.Checks.Select(c => c.Status));
        Assert.Equal(["Shelves are level", "Shelves may sag", "Too wide to build"], result.Checks.Select(c => c.Title));
        Assert.Equal(["0\" off", "40\" span", "4\" over"], result.Checks.Select(c => c.Detail));
    }

    [Fact]
    public void CR16_AC1_AFailFromAWarningSeverityRuleDoesNotBlock()
    {
        var result = Configure(ChecksPlan.TooTall());

        var check = Assert.Single(result.Checks);
        Assert.Equal((CheckStatus.Fail, ValidationSeverity.Warning), (check.Status, check.Severity));
        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.NotNull(result.Result);
    }

    [Fact]
    public void CR16_AC2_ValidationIsTheChecksWithoutThePasses()
    {
        var result = Configure(new ChecksPlan());

        Assert.Collection(result.Validation,
            m => Assert.Equal((ValidationSeverity.Warning, "SHELF_SAG", "Shelves wider than 36\" may sag."), (m.Severity, m.Code, m.Message)),
            m => Assert.Equal((ValidationSeverity.Error, "SHELF_TOO_WIDE", "A shelf wider than 44\" will sag under totes."), (m.Severity, m.Code, m.Message)));
    }

    [Fact]
    public void CR16_Req5_ABlockedBuildStillListsItsChecks()
    {
        var result = Configure(new ChecksPlan());

        Assert.Equal(ConfigureOutcome.Invalid, result.Outcome);
        Assert.Null(result.Result);
        Assert.Equal(3, result.Checks.Count);
    }

    [Fact]
    public void CR16_AC3_APlanThatReportsNoChecksHasAnEmptyList()
    {
        // test-shelf at 30" reports nothing.
        var result = new PlanEngine(new PlanCatalog([new TestShelfPlan()]), InMemoryReferenceDataProvider.Default())
            .Configure(TestShelfPlan.Id, null, new RawInputs { Values = new Dictionary<string, string> { ["width"] = "30" } });

        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.Empty(result.Checks);
        Assert.Empty(result.Validation);
    }

    [Fact]
    public void CR16_AC3_APlanWithOnlyMessagesListsThemAsChecksToo()
    {
        // test-shelf at 40" predates CR-16: its one warning is also its one check, status from severity.
        var result = new PlanEngine(new PlanCatalog([new TestShelfPlan()]), InMemoryReferenceDataProvider.Default())
            .Configure(TestShelfPlan.Id, null, new RawInputs { Values = new Dictionary<string, string> { ["width"] = "40" } });

        Assert.Equal(result.Validation, result.Checks);
        Assert.Equal(CheckStatus.Warn, Assert.Single(result.Checks).Status);
    }

    [Fact]
    public void CR16_AC7_PlanEngineDoesNotTreatAPassAsAnError()
    {
        var result = Configure(PassingOnly());

        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.NotNull(result.Result);
        Assert.Empty(result.Validation);
        Assert.Equal(CheckStatus.Ok, Assert.Single(result.Checks).Status);
    }

    [Fact]
    public void CR16_AC7_ShowcaseCheckDoesNotTreatAPassAsAnError()
    {
        var plan = new ChecksPlan
        {
            Checks = [ChecksPlan.Ok],
            Showcase = [new ShowcasePreset { Name = "Plain", Inputs = new Dictionary<string, string>() }],
        };

        Assert.Empty(ShowcaseCheck.Problems([plan], InMemoryReferenceDataProvider.Default()));
    }

    [Fact]
    public void CR16_Req4_StatusFollowsSeverityUnlessTheRuleSetsIt()
    {
        ValidationMessage Message(ValidationSeverity severity) => new() { Severity = severity, Code = "X", Message = "x" };

        Assert.Equal(CheckStatus.Ok, Message(ValidationSeverity.Pass).Status);
        Assert.Equal(CheckStatus.Warn, Message(ValidationSeverity.Warning).Status);
        Assert.Equal(CheckStatus.Fail, Message(ValidationSeverity.Error).Status);
        Assert.Equal(CheckStatus.Fail, (Message(ValidationSeverity.Warning) with { Status = CheckStatus.Fail }).Status);
        Assert.Equal(CheckStatus.Ok, (Message(ValidationSeverity.Pass) with { Status = CheckStatus.Ok }).Status);
    }
}
