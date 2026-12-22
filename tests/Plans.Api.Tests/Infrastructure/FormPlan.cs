using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Api.Tests.Infrastructure;

/// <summary>
/// <c>form-plan@1</c>: covers the input types <see cref="Core.Tests.Engine.TestShelfPlan"/> doesn't
/// (a yes/no and a repeating group whose items pick a tote), so the API tests see every input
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
        ? [Wheels, Bins]
        : [Wheels]);

    public static readonly BoolInput Wheels = new()
    {
        Key = "wheels", Label = "Casters", Group = "Base", Order = 10, Help = "Adds a caster under each corner.", Default = true,
    };

    public static readonly RepeatingGroupInput Bins = new()
    {
        Key = "bins", Label = "Bins", Group = "Bins", Order = 20, MinItems = 1, MaxItems = 4, DefaultItems = 2,
        Items =
        [
            new CatalogRefInput { Key = "tote", Label = "Tote", Group = "Bins", Order = 1, Catalog = ReferenceCatalogs.Totes, Default = "greenmade-27" },
            new NumberInput { Key = "height", Label = "Height", Group = "Bins", Order = 2, Unit = NumberUnit.Inches, Min = 4, Max = 12, Step = 0.25m, Default = 6 },
        ],
    };

    public IReadOnlyList<string> StockIds { get; } = [];

    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => [];

    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => new();
}
