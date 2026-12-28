using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Api.Tests.Infrastructure;

/// <summary>
/// <c>form-plan@1</c>: covers the input types <see cref="Core.Tests.Engine.TestShelfPlan"/> doesn't
/// (a yes/no and a tote), so the API tests see every input
/// type on the wire. Its only part is one plain board.
/// </summary>
internal sealed class FormPlan(bool withTotes = true) : IPlanGenerator
{
    public const string Id = "form-plan";

    public PlanIdentity Identity { get; } = new()
    {
        Id = Id, Version = 1, Name = "Form plan", Status = PlanStatus.Coming, Access = PlanAccess.Paid, PriceCents = 1000, Build = PlanBuild.FirstBuild, Category = "Test", Summary = "Test plan.", Position = 1,
        Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
    };

    public InputSchema Schema { get; } = new(withTotes
        ? [Wheels, Bin]
        : [Wheels]);

    public static readonly BoolInput Wheels = new()
    {
        Key = "wheels", Label = "Casters", Group = "Base", Order = 10, Help = "Adds a caster under each corner.", Default = true,
    };

    public static readonly CatalogRefInput Bin = new()
    {
        Key = "bin", Label = "Bin", Group = "Bins", Order = 20, Catalog = ReferenceCatalogs.Totes, Default = "greenmade-27",
    };

    public IReadOnlyList<string> StockIds { get; } = [];

    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => [];

    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => new();
}
