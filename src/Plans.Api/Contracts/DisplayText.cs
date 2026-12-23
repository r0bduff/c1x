using System.Globalization;
using Plans.Core.Engine;
using Plans.Core.Results;
using Plans.Core.Units;

namespace Plans.Api.Contracts;

/// <summary>
/// The display text sent alongside numbers, so every screen shows them the same way (PE-D1):
/// inches as a tape measure reads them (PE-D5, <c>30 1/2"</c>), counts as the plain number
/// (<c>25</c>) and square feet to one decimal place (<c>15.8 sq ft</c>), the formats proposed in
/// the paper test's CR-E; feet in feet and inches (<c>8'</c>, <c>10' 6"</c>; CR-13, PE-D25).
/// </summary>
public static class DisplayText
{
    /// <summary>The OpenAPI description of every summary <c>text</c> (CR-13.AC4).</summary>
    public const string SummaryTextDescription =
        "The value as people read it, by unit: in = inches to the nearest 1/16 (91 1/2\"); " +
        "ft = feet and inches, from the value times 12 (8', 10' 6\", 7' 1/2\"; under 24 in it stays in inches); " +
        "count = the plain number (25); sqft = square feet to one decimal place (15.8 sq ft); " +
        "degrees = degrees to 0.1 (13.8°); cubic-feet = cubic feet to one decimal place (24.1 cu ft).";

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
        SummaryUnit.Feet => InchFormatter.Format(value * 12, LengthStyle.Size),
        SummaryUnit.Degrees =>
            Math.Round(value, 1, MidpointRounding.AwayFromZero).ToString("0.#", CultureInfo.InvariantCulture) + "°",
        SummaryUnit.CubicFeet =>
            Math.Round(value, 1, MidpointRounding.AwayFromZero).ToString("0.0", CultureInfo.InvariantCulture) + " cu ft",
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Not a summary unit."),
    };
}
