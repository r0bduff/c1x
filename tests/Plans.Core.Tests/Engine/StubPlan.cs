using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Tests.Engine;

/// <summary>A plan with whatever identity and schema a catalog test needs; never configured.</summary>
internal sealed class StubPlan(string id, int version, InputSchema? schema = null) : IPlanGenerator
{
    public PlanIdentity Identity { get; } = new()
    {
        Id = id, Version = version, Name = $"Stub {id}", Status = PlanStatus.Coming,
        Access = PlanAccess.Free, Category = "Test",
    };

    public InputSchema Schema { get; } = schema ?? new([]);

    public IReadOnlyList<string> StockIds { get; } = [];

    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => [];

    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => new();
}
