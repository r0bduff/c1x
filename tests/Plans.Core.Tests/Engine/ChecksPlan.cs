using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Rules;

namespace Plans.Core.Tests.Engine;

/// <summary>
/// <c>checks-plan@1</c>: a test-only plan with no inputs whose <c>Validate</c> returns the checks it is
/// given (CR-16). By default one <c>ok</c>, one <c>warn</c> and one <c>fail</c> (an error, so the build
/// is blocked). Public so the API tests can register it too.
/// </summary>
public sealed class ChecksPlan : IPlanGenerator
{
    public const string Id = "checks-plan";

    public static readonly ValidationMessage Ok = new()
    {
        Severity = ValidationSeverity.Pass, Code = "SHELF_LEVEL", Title = "Shelves are level", Detail = "0\" off",
        Message = "The shelves are level.",
    };

    public static readonly ValidationMessage Warn = new()
    {
        Severity = ValidationSeverity.Warning, Code = "SHELF_SAG", InputKey = "width", Title = "Shelves may sag",
        Detail = "40\" span", Message = "Shelves wider than 36\" may sag.",
        Values = new Dictionary<string, decimal> { ["width"] = 40m },
    };

    public static readonly ValidationMessage Fail = new()
    {
        Severity = ValidationSeverity.Error, Code = "SHELF_TOO_WIDE", InputKey = "width", Title = "Too wide to build",
        Detail = "4\" over", Message = "A shelf wider than 44\" will sag under totes.",
    };

    /// <summary>A plan whose only check is the shared size-limit rule failing: a warning shown as <c>fail</c>.</summary>
    public static ChecksPlan TooTall() =>
        new() { Checks = [SharedRules.CheckSizeLimit(84.5m, 72m, Axis.Y, "Max height", "ceilingHeight")] };

    public IReadOnlyList<ValidationMessage> Checks { get; init; } = [Ok, Warn, Fail];

    public PlanIdentity Identity { get; } = new()
    {
        Id = Id, Version = 1, Name = "Checks plan", Status = PlanStatus.Live, Access = PlanAccess.Free, Build = PlanBuild.BuiltAndTested, Category = "Test", Summary = "Test plan.", Position = 1,
        Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
    };

    public InputSchema Schema { get; } = new([]);

    public IReadOnlyList<string> StockIds { get; } = [];

    /// <summary>None unless a showcase test supplies some.</summary>
    public IReadOnlyList<ShowcasePreset> Showcase { get; init; } = [];

    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => Checks;

    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => new();
}
