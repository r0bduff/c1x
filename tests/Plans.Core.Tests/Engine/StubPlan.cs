using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Tests.Engine;

/// <summary>A plan with whatever identity and schema a test needs, always generating <see cref="Result"/>.</summary>
internal sealed class StubPlan(string id, int version, InputSchema? schema = null) : IPlanGenerator
{
    public PlanIdentity Identity { get; init; } = new()
    {
        Id = id, Version = version, Name = $"Stub {id}", Status = PlanStatus.Coming,
        Access = PlanAccess.Free, Build = PlanBuild.BuiltAndTested, Category = "Test", Summary = "Test plan.", Position = 1,
        Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
    };

    public InputSchema Schema { get; init; } = schema ?? new([]);

    public IReadOnlyList<string> StockIds { get; init; } = [];

    public IReadOnlyList<ShowcasePreset> Showcase { get; init; } = [];

    public IReadOnlyList<PlanView> Views { get; init; } = [];

    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => [];

    public PlanResult Result { get; init; } = new();

    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => Result;
}
