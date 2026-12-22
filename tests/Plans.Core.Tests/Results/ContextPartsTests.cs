using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;

namespace Plans.Core.Tests.Results;

/// <summary>EP-Plan-Engine/CR-30: hardware, round and context parts.</summary>
public class ContextPartsTests
{
    private static readonly ConfigureResult Answer = new PlanEngine(
            new PlanCatalog([new TestContextPlan()]), TestContextPlan.ReferenceData())
        .Configure(TestContextPlan.Id, null, RawInputs.Empty);

    private static IReadOnlyList<ResultProblem> Check(PlanResult result) => PlanResultChecker.Check(result, Answer.Reference);

    private static PlanResult Change(string id, Func<Part, Part> change) =>
        Answer.Result! with { Parts = [.. Answer.Result!.Parts.Select(p => p.Id == id ? change(p) : p)] };

    /// <summary>Every problem is a role rule naming one of <paramref name="ids"/>, and there is one for each.</summary>
    private static void FailsNaming(PlanResult result, params string[] ids)
    {
        var problems = Check(result).Where(p => p.Rule == CheckRule.RoleRules).ToList();
        Assert.Equal(ids.Length, problems.Count);
        Assert.All(ids, id => Assert.Contains(problems, p => p.Message.Contains($"'{id}'")));
    }

    [Fact]
    public void CR30_TheTestPlanPassesTheCheck() => Assert.Empty(Check(Answer.Result!));

    [Fact]
    public void CR30_AC2_TheBoardLayoutHoldsOnlyCutParts()
    {
        Assert.Equal(["A-01"],
            Answer.Layout!.Stocks.SelectMany(s => s.Boards).SelectMany(b => b.Pieces).Select(p => p.PartNumber));
        // The clear roof panel is on the sheet layout like any sheet part (Req 3, AC10).
        Assert.Equal(["B-01"],
            Answer.Layout.Sheets.SelectMany(s => s.Sheets).SelectMany(s => s.Strips).SelectMany(s => s.Parts).Select(p => p.PartNumber));
    }

    [Fact]
    public void CR30_AC3_ContextPartsAreLeftOutOfTheOverallSize()
    {
        var extent = Answer.Result!.Extent!.Value;

        Assert.Equal((0m, 48m), (extent.Min.X, extent.Size.X));
        Assert.Equal(0m, extent.Min.Z);
        Assert.Null((Answer.Result with { Parts = [.. Answer.Result.Parts.Where(p => p.Role == PartRole.Context)] }).Extent);
    }

    [Fact]
    public void CR30_AC4_ACutCylinderAndWallHardwareFail()
    {
        FailsNaming(Change("base", p => p with { Shape = PartShape.Cylinder }), "base");
        FailsNaming(Change("lag", p => p with { Appearance = Appearance.Wall }), "lag");
        FailsNaming(Change("base", p => p with { Appearance = Appearance.Metal }), "base");
    }

    [Fact]
    public void CR30_AC5_AGroupedDrillCountsOnce() => Assert.Equal(1, Answer.Result!.QuantityOf("T-01"));

    [Fact]
    public void CR30_AC8_StepsFitTheRole()
    {
        FailsNaming(Change("stud-1", p => p with { Step = 1 }), "stud-1");
        FailsNaming(Change("base", p => p with { Step = null }), "base");
        FailsNaming(Change("grip", p => p with { Step = null }), "grip");
        Assert.Null(Answer.Result!.Parts.Single(p => p.Id == "lag").Step);   // hardware without a step passes (above)
    }

    [Fact]
    public void CR30_AC9_HardwareGroupsPassAndCutGroupsFail()
    {
        Assert.Equal(1, Answer.Result!.QuantityOf("H-01"));

        var cut = Answer.Result with
        {
            Parts = [.. Answer.Result.Parts.Select(p => p.Role == PartRole.Cut ? p with { Group = "cuts" } : p)],
        };
        Assert.Contains(Check(cut), p => p.Rule == CheckRule.GroupConsistency);

        // A group never spans roles.
        Assert.Contains(Check(Change("leaf-b", p => p with { Role = PartRole.Reference, Appearance = Appearance.ReferenceBody })),
            p => p.Rule == CheckRule.GroupConsistency);
    }

    [Fact]
    public void CR30_AC10_ClearIsOnlyForACutPartOnGlazing()
    {
        Assert.Empty(Check(Answer.Result!));
        Assert.Equal(PartRole.Cut, Answer.Result!.Parts.Single(p => p.Stock == TestContextPlan.Roof).Role);   // the cut list is the cut parts
        FailsNaming(Change("base", p => p with { Appearance = Appearance.Clear }), "base");
        FailsNaming(Change("grip", p => p with { Appearance = Appearance.Clear }), "grip");
    }
}
