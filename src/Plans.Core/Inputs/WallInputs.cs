using Plans.Core.Results;
using Plans.Core.Rules;

namespace Plans.Core.Inputs;

/// <summary>The wall measurements shared by plans that hang from wood studs (CR-32).</summary>
public static class WallInputs
{
    public const string StudSpacingKey = "studSpacing";
    public const string FirstStudKey = "firstStud";
    public const string FreeWallKey = "freeWall";

    private const string FreeWallLabel = "Free wall width";
    private const decimal EdgeClearance = 0.75m;

    /// <summary>Adds the shared wall inputs to a plan's schema with the plan's defaults.</summary>
    public static IReadOnlyList<InputDefinition> Define(
        decimal firstStud, string studSpacing = "16", decimal? freeWall = null, int order = 100) =>
    [
        new ChoiceInput
        {
            Key = StudSpacingKey, Label = "Stud spacing", Group = "Wall", Order = order,
            Help = "Measure from the centre of one stud to the centre of the next.",
            Options = [new("16", "16 in on centre"), new("24", "24 in on centre")], Default = studSpacing,
        },
        new NumberInput
        {
            Key = FirstStudKey, Label = "Stud offset", Group = "Wall", Order = order + 1,
            Help = "Measure from the build's left end to the centre of any stud within 24 inches to the right.",
            Unit = NumberUnit.Inches, Min = 0, Max = 24, Step = 0.0625m, Default = firstStud,
        },
        new NumberInput
        {
            Key = FreeWallKey, Label = FreeWallLabel, Group = "Wall", Order = order + 2,
            Help = "Enter how much clear wall width you have, or leave this blank.",
            Unit = NumberUnit.Inches, Min = 24, Max = 240, Step = 0.5m, Optional = true, Default = freeWall,
        },
    ];

    /// <summary>
    /// Returns usable stud centres from left to right, measured from the build's left end. What is screwed to the wall is
    /// <paramref name="width"/> wide and starts at <paramref name="left"/>.
    /// </summary>
    public static IEnumerable<decimal> StudCentres(decimal width, NormalizedInputs inputs, decimal left = 0)
    {
        var spacing = inputs.GetChoice(StudSpacingKey) == "16" ? 16m : 24m;
        var firstStud = inputs.GetNumber(FirstStudKey)!.Value;
        var firstCentre = firstStud + decimal.Ceiling((left + EdgeClearance - firstStud) / spacing) * spacing;
        var lastCentre = left + width - EdgeClearance;

        for (var centre = firstCentre; centre <= lastCentre; centre += spacing)
            yield return centre;
    }

    /// <summary>The same width warning as the tote wall, using the shared wall width input.</summary>
    public static ValidationMessage CheckFreeWall(decimal width, NormalizedInputs inputs) =>
        SharedRules.CheckSizeLimit(width, inputs.GetNumber(FreeWallKey), Axis.X, FreeWallLabel, FreeWallKey);
}
