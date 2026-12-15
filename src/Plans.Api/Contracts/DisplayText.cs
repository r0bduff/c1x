using System.Globalization;
using Plans.Core.Engine;
using Plans.Core.Results;
using Plans.Core.Units;

namespace Plans.Api.Contracts;

/// <summary>
/// The display text sent alongside numbers, so every screen shows them the same way (PE-D1):
/// inches as a tape measure reads them (PE-D5, <c>30 1/2"</c>), counts as the plain number
/// (<c>25</c>) and square feet to one decimal place (<c>15.8 sq ft</c>), the formats proposed in
/// the paper test's CR-E; feet to at most one decimal place (<c>8 ft</c>, <c>10.5 ft</c>; CR-09).
/// </summary>
public static class DisplayText
{
    public static string Inches(decimal inches) => InchFormatter.Format(inches);

    public static string For(PlanSkill skill) => skill switch
    {
        PlanSkill.Beginner => "Beginner",
        PlanSkill.BeginnerPlus => "Beginner+",
        PlanSkill.Intermediate => "Intermediate",
        _ => throw new ArgumentOutOfRangeException(nameof(skill), skill, "Not a skill."),
    };

    public static string For(decimal value, SummaryUnit unit) => unit switch
    {
        SummaryUnit.Inches => Inches(value),
        SummaryUnit.Count => value.ToString("0.############################", CultureInfo.InvariantCulture),
        SummaryUnit.SquareFeet =>
            Math.Round(value, 1, MidpointRounding.AwayFromZero).ToString("0.0", CultureInfo.InvariantCulture) + " sq ft",
        SummaryUnit.Feet =>
            Math.Round(value, 1, MidpointRounding.AwayFromZero).ToString("0.#", CultureInfo.InvariantCulture) + " ft",
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Not a summary unit."),
    };
}
