using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using static Plans.Core.Results.PartDimension;

namespace Plans.Core.Tests.Engine;

/// <summary>
/// <c>test-context@1</c> (CR-30): a 48" build with a clear roof panel, a two-leaf cylinder hinge, a lag head with no
/// step, a drill of one cylinder and two boxes, and two 120" context studs behind it.
/// </summary>
public sealed class TestContextPlan : IPlanGenerator
{
    public const string Id = "test-context";
    public const string Roof = "poly-corrugated-8ft";

    public static readonly StockSpec RoofPanel = new()
    {
        Id = Roof, DisplayName = "Roof panel", ActualThickness = 0.5m, ActualWidth = 26m, Treated = false,
        Kind = StockKind.Sheet, Glazing = true, LengthsAvailable = [96m], Offers = InMemoryReferenceDataProvider.PricedAt(96m),
    };

    public static InMemoryReferenceDataProvider ReferenceData() => new(
        [InMemoryReferenceDataProvider.Greenmade27], [InMemoryReferenceDataProvider.TwoByFour, RoofPanel]);

    public PlanIdentity Identity { get; } = new()
    {
        Id = Id, Version = 1, Name = "Test context", Status = PlanStatus.Live,
        Access = PlanAccess.Free, Build = PlanBuild.BuiltAndTested, Category = "Test", Summary = "Test plan.", Position = 1,
        Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
    };

    public InputSchema Schema { get; } = new([]);

    public IReadOnlyList<string> StockIds { get; } = ["2x4", Roof];

    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => [];

    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
    {
        static Part Make(string id, string number, PartRole role, string stock, decimal length, decimal width,
            decimal thickness, Vec3 min, Appearance appearance, int? step, PartShape shape = PartShape.Box, string? group = null) => new()
        {
            Id = id, PartNumber = number, Name = id, Role = role, Stock = stock, Length = length, Width = width,
            Thickness = thickness, Min = min, Orientation = new(Length, Thickness, Width), Appearance = appearance,
            Assemble = AssembleStyle.Grow, Step = step, Shape = shape, Group = group,
        };

        Part Leaf(string id, decimal x) => Make(id, "H-01", PartRole.Hardware, "hinge", 3m, 0.5m, 0.5m, new(x, 2m, 3.5m),
            Appearance.Metal, 1, PartShape.Cylinder, "hinge-1");

        Part Drill(string id, decimal length, decimal y, PartShape shape) => Make(id, "T-01", PartRole.Reference, "drill",
            length, 3m, 3m, new(10m, y, 0m), Appearance.ReferenceBody, 1, shape, "drill-1");

        Part Stud(string id, decimal z) => Make(id, "W-01", PartRole.Context, "stud", 120m, 3.5m, 1.5m, new(-20m, 0m, z),
            Appearance.Wall, null);

        return new PlanResult
        {
            Parts =
            [
                Make("base", "A-01", PartRole.Cut, "2x4", 48m, 3.5m, 1.5m, new(0m, 0m, 0m), Appearance.Lumber, 1),
                Make("roof", "B-01", PartRole.Cut, Roof, 48m, 26m, 0.5m, new(0m, 20m, 0m), Appearance.Clear, 1),
                Leaf("leaf-a", 1m),
                Leaf("leaf-b", 4m),
                Make("lag", "L-01", PartRole.Hardware, "lag", 0.25m, 0.75m, 0.75m, new(20m, 1.5m, 0m), Appearance.Metal,
                    null, PartShape.Cylinder),
                Drill("grip", 4m, 5m, PartShape.Cylinder),
                Drill("head", 7m, 8m, PartShape.Box),
                Drill("battery", 3m, 2m, PartShape.Box),
                Stud("stud-1", -1.5m),
                Stud("stud-2", -3m),
            ],
            Hardware = [new HardwareItem("SCR-158", "1 5/8\" wood screw", 4, HardwareUnit.Each)],
            Steps = [new AssemblyStep { Number = 1, TitleKey = "build", Title = "Build", PartNumbers = ["A-01", "B-01", "H-01", "T-01"] }],
        };
    }
}
