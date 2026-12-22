using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using static Plans.Core.Results.PartDimension;

namespace Plans.Core.Tests.Engine;

/// <summary>
/// <c>test-sheet@1</c>: a test-only plan with one part cut from a plywood sheet (CR-23), of a
/// size set by its inputs. <see cref="Thickness"/> overrides the part's thickness (default: the
/// sheet's real thickness) so a test can ask for a wrong one.
/// </summary>
public sealed class TestSheetPlan : IPlanGenerator
{
    public const string Id = "test-sheet";
    public const string Stock = "plywood-3-4";

    public static readonly NumberInput PanelLength = new()
    {
        Key = "length", Label = "Length", Group = "Size", Order = 10,
        Unit = NumberUnit.Inches, Min = 6, Max = 120, Step = 0.5m, Default = 30,
    };

    public static readonly NumberInput PanelWidth = new()
    {
        Key = "width", Label = "Width", Group = "Size", Order = 20,
        Unit = NumberUnit.Inches, Min = 6, Max = 120, Step = 0.5m, Default = 24,
    };

    public decimal? Thickness { get; init; }

    public PlanIdentity Identity { get; } = new()
    {
        Id = Id, Version = 1, Name = "Test sheet", Status = PlanStatus.Live,
        Access = PlanAccess.Free, Build = PlanBuild.BuiltAndTested, Category = "Test", Summary = "Test plan.", Position = 1,
        Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
    };

    public InputSchema Schema { get; } = new([PanelLength, PanelWidth]);

    public IReadOnlyList<string> StockIds { get; } = [Stock];

    public IReadOnlyList<ShowcasePreset> Showcase { get; init; } = [];

    public IReadOnlyList<PlanView> Views { get; init; } = [];

    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => [];

    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
    {
        var sheet = reference.GetStock(Stock);
        return new PlanResult
        {
            Parts =
            [
                new Part
                {
                    Id = "panel", PartNumber = "P-01", Name = "Panel", Role = PartRole.Cut, Stock = Stock,
                    Length = inputs.GetNumber(PanelLength.Key)!.Value, Width = inputs.GetNumber(PanelWidth.Key)!.Value,
                    Thickness = Thickness ?? sheet.ActualThickness, Min = new Vec3(0, 0, 0),
                    Orientation = new Orientation(Length, PartDimension.Width, Thickness2),
                    Appearance = Appearance.Sheet, Assemble = AssembleStyle.Drop, Step = 1,
                },
            ],
            Steps = [new AssemblyStep { Number = 1, TitleKey = "cut-panel", Title = "Cut the panel", PartNumbers = ["P-01"] }],
        };
    }

    // PartDimension.Thickness, named so it doesn't clash with the Thickness property above.
    private const PartDimension Thickness2 = PartDimension.Thickness;
}
