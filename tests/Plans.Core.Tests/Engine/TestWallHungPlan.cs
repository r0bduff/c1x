using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Rules;
using Plans.Core.Tests.Results;

namespace Plans.Core.Tests.Engine;

public sealed class TestWallHungPlan : IPlanGenerator
{
    public const string Id = "test-wall-hung";

    public PlanIdentity Identity { get; init; } = new()
    {
        Id = Id, Version = 1, Name = "Test wall-hung plan", Status = PlanStatus.Live,
        Access = PlanAccess.Free, Build = PlanBuild.BuiltAndTested, Category = "Test", Summary = "Test plan.", Position = 1,
        Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day", WallHung = true,
        Caution = new("Check first", ["Check that the build spans at least two studs."]),
    };

    /// <summary>False unless a test wants a drill on the backer: three boxes that are shown, not cut.</summary>
    public bool ShowsADrill { get; init; }

    public InputSchema Schema { get; } = new(
    [
        new NumberInput
        {
            Key = "width", Label = "Width", Group = "Size", Order = 10,
            Unit = NumberUnit.Inches, Min = 12, Max = 96, Step = 0.25m, Default = 48,
        },
        .. WallInputs.Define(firstStud: 4),
    ]);

    public IReadOnlyList<string> StockIds => ["2x4"];

    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference)
    {
        var width = inputs.GetNumber("width")!.Value;
        return
        [
            SharedRules.CheckStudsHit(WallInputs.StudCentres(width, inputs).Count()),
            WallInputs.CheckFreeWall(width, inputs),
        ];
    }

    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => new()
    {
        Parts =
        [
            SampleResults.Lumber("backer", "B-01", inputs.GetNumber("width")!.Value,
                SampleResults.FlatInXY, new Vec3(0, 0, 0), 1),
            .. ShowsADrill ? SampleResults.Drill(1).Select(box => box with { Step = 2 }) : [],
        ],
        Steps =
        [
            new()
            {
                Number = 1, TitleKey = "cut", Title = "Cut the backer", PartNumbers = ["B-01"],
                Phase = "Cut", Caption = "Cut the backer to length.",
            },
            new()
            {
                Number = 2, TitleKey = "anchor", Title = "Anchor the backer",
                Phase = "Mount", Anchor = true, Caption = "Drive 4 #10 x 3 in. structural screws into studs.",
            },
        ],
    };
}
