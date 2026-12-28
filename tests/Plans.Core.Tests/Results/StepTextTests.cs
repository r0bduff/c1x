using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using static Plans.Core.Tests.Results.SampleResults;

namespace Plans.Core.Tests.Results;

/// <summary>CR-21: steps in phases with words, and the shared step check in <see cref="PlanResultChecker"/>.</summary>
public class StepTextTests
{
    [Theory]
    [InlineData(true, "Step 2")]
    [InlineData(false, "test-shelf@1")]
    public void ST06_AC4_AZeroViewFailsTheSharedStepCheck(bool stepOverride, string name)
    {
        var result = Valid();
        var identity = new TestShelfPlan().Identity;
        if (stepOverride)
            result = result.WithStep(2, step => step with { View = new(0, 0, 0) });
        else
            identity = identity with { DefaultView = new(0, 0, 0) };

        var problem = Assert.Single(PlanResultChecker.Check(result, identity: identity));
        Assert.Equal(CheckRule.StepText, problem.Rule);
        Assert.Contains(name, problem.Message);
        Assert.Contains("view must be nonzero", problem.Message);
    }

    /// <summary>The sample result with its three steps given phases and captions.</summary>
    private static PlanResult Phased(string phase1 = "Cut", string phase2 = "Frames", string phase3 = "Rails") =>
        Valid()
            .WithStep(1, s => s with { Phase = phase1, Caption = "Cut the posts to 76 in.", People = 1 })
            .WithStep(2, s => s with { Phase = phase2, Caption = "Screw the rails on." })
            .WithStep(3, s => s with { Phase = phase3, Caption = "Set the totes in.", People = 2 });

    private static void AssertOnlyProblem(PlanResult result, params string[] mentions)
    {
        var problem = Assert.Single(PlanResultChecker.Check(result));
        Assert.Equal(CheckRule.StepText, problem.Rule);
        foreach (var text in mentions)
            Assert.Contains(text, problem.Message);
    }

    [Fact]
    public void CR21_AC1_ATestPlanInThreePhasesReturnsEveryFieldInOrderAndPassesTheCheck()
    {
        var plan = new TestShelfPlan { StepText = true };
        var result = new PlanEngine(new PlanCatalog([plan]), InMemoryReferenceDataProvider.Default())
            .Configure(plan.Identity.Id, null, RawInputs.Empty).Result!;

        Assert.Empty(PlanResultChecker.Check(result));
        Assert.Equal([1, 2, 3], result.Steps.Select(s => s.Number));
        Assert.Equal(["Cut", "Frames", "Rails"], result.Steps.Select(s => s.Phase));
        Assert.All(result.Steps, s => Assert.False(string.IsNullOrWhiteSpace(s.Caption)));
        Assert.Equal([1, 2, 1], result.Steps.Select(s => s.People));
        Assert.Equal(["side-left", "side-right"], result.Steps[0].WorksOn);
        Assert.Equal("Clamp before driving screws.", result.Steps[1].Caution);
        Assert.NotNull(result.Steps[0].Check);
    }

    [Fact]
    public void CR21_AC2_AStepKeepsTheIdsOfTenWorkedOnParts()
    {
        var ids = Enumerable.Range(1, 10).Select(i => $"part-{i}").ToList();

        Assert.Equal(ids, (Step(1, [], []) with { WorksOn = ids }).WorksOn);
    }

    [Fact]
    public void CR21_AC3_APhaseThatComesBackFailsNamingTheStep()
    {
        AssertOnlyProblem(Phased(phase3: "Cut"), "Step 3", "'Cut'");   // Cut, Frames, Cut
    }

    [Fact]
    public void CR21_AC3_ConsecutiveStepsMayShareAPhase()
    {
        Assert.Empty(PlanResultChecker.Check(Phased(phase2: "Cut")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CR21_AC4_AnEmptyCaptionFailsNamingTheStepAndField(string? caption)
    {
        AssertOnlyProblem(Phased().WithStep(2, s => s with { Caption = caption }), "Step 2", "caption");
    }

    [Fact]
    public void CR21_AC4_ACaptionOver300CharactersFails()
    {
        AssertOnlyProblem(Phased().WithStep(2, s => s with { Caption = new string('a', 301) }), "Step 2", "caption");
        Assert.Empty(PlanResultChecker.Check(Phased().WithStep(2, s => s with { Caption = new string('a', 300) })));
    }

    [Fact]
    public void CR21_AC4_ACheckOrCautionOver200CharactersFails()
    {
        AssertOnlyProblem(Phased().WithStep(1, s => s with { Check = new string('a', 201) }), "Step 1", "check");
        AssertOnlyProblem(Phased().WithStep(1, s => s with { Caution = new string('a', 201) }), "Step 1", "caution");
        Assert.Empty(PlanResultChecker.Check(Phased().WithStep(1, s => s with { Check = new string('a', 200) })));
    }

    [Fact]
    public void CR21_Req2_TextIsAsciiAndAtMostFourSentences()
    {
        AssertOnlyProblem(Phased().WithStep(1, s => s with { Caption = "Cut to 76”." }), "Step 1", "ASCII");
        AssertOnlyProblem(Phased().WithStep(1, s => s with { Caption = "One. Two. Three. Four. Five." }), "Step 1", "sentences");
        Assert.Empty(PlanResultChecker.Check(Phased().WithStep(1, s => s with { Caption = "Cut to 0.75 in. Check it. Stack them." })));
    }

    [Theory]
    [InlineData("")]
    [InlineData("One two three four five")]
    public void CR21_Req1_APhaseIsOneToFourWords(string phase)
    {
        AssertOnlyProblem(Phased(phase1: phase), "Step 1", "phase");
    }

    [Fact]
    public void CR21_Req1_APhaseIsPlainAscii()
    {
        AssertOnlyProblem(Phased(phase1: "Cut it"), "Step 1", "phase", "ASCII");
        AssertOnlyProblem(Phased(phase1: "Rails and totes too"), "Step 1", "phase");
    }

    [Fact]
    public void CR21_AC6_AWorkedOnIdIsCheckedEvenBeforeThePlanDeclaresPhases()
    {
        var problems = PlanResultChecker.Check(Valid().WithStep(1, s => s with { WorksOn = ["no-such-part"] }));

        Assert.Contains(problems, p => p.Rule == CheckRule.StepText && p.Message.Contains("'no-such-part'"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void CR21_Req4_PeopleIsOneOrTwo(int people)
    {
        AssertOnlyProblem(Phased().WithStep(1, s => s with { People = people }), "Step 1", "people");
    }

    [Fact]
    public void CR21_AC6_AWorkedOnIdThatIsNotInTheResultFailsNamingTheId()
    {
        var real = Valid().Parts[0].Id;

        Assert.Empty(PlanResultChecker.Check(Phased().WithStep(1, s => s with { WorksOn = [real] })));
        AssertOnlyProblem(Phased().WithStep(1, s => s with { WorksOn = [real, "no-such-part"] }), "Step 1", "'no-such-part'");
    }

    [Fact]
    public void CR21_AC5_StepsWithoutPhasesOrCaptionsAreNotCheckedAndKeepTheOldShape()
    {
        var result = Valid();

        Assert.Empty(PlanResultChecker.Check(result));
        Assert.All(result.Steps, s =>
        {
            Assert.Null(s.Phase);
            Assert.Null(s.Caption);
            Assert.Equal(1, s.People);
            Assert.Empty(s.WorksOn);
        });
    }
}
