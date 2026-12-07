using Plans.Core.Results;
using Plans.Core.Units;

namespace Plans.Core.Rules;

/// <summary>
/// Fit and safety checks most plans share (design doc §5.4, ST-06), so every plan words the same
/// problem the same way. Each rule is a pure function: the plan supplies the numbers and its own
/// limits (PE-D13), the rule supplies the check and a ready-to-show message, or null when all is well.
/// </summary>
/// <remarks>
/// Rules never throw, for any decimal input (PE-D14: validation returns data). Being exactly at a
/// limit is fine; only going over it is reported. Lengths in messages go through
/// <see cref="InchFormatter"/>, like every length shown to a user (PE-D5).
/// </remarks>
public static class SharedRules
{
    /// <summary>
    /// Error <see cref="RuleCodes.CeilingExceeded"/> when <paramref name="overallHeight"/> is above
    /// <paramref name="ceilingHeight"/>; null when it fits or no ceiling was given (the input is optional).
    /// </summary>
    /// <param name="inputKey">The input the message points at (usually the ceiling input), or null.</param>
    public static ValidationMessage? CheckCeiling(decimal overallHeight, decimal? ceilingHeight, string? inputKey)
    {
        if (ceilingHeight is not { } ceiling || overallHeight <= ceiling)
            return null;

        return new ValidationMessage
        {
            Severity = ValidationSeverity.Error,
            Code = RuleCodes.CeilingExceeded,
            InputKey = inputKey,
            Message = $"{InchFormatter.Format(overallHeight)} tall, but your ceiling is " +
                      $"{InchFormatter.Format(ceiling)}: {FormatExcess(overallHeight, ceiling)} too tall.",
            Values = new Dictionary<string, decimal>
            {
                [RuleValueKeys.OverallHeight] = overallHeight,
                [RuleValueKeys.CeilingHeight] = ceiling,
            },
        };
    }

    /// <summary>
    /// Warning <see cref="RuleCodes.ReachHigh"/> when <paramref name="height"/> is above the plan's
    /// <paramref name="threshold"/>; otherwise null.
    /// </summary>
    /// <param name="whatLabel">What is that high, as the message should start, e.g. "Top row rail".</param>
    /// <param name="inputKey">The input that drives the height (e.g. <c>rows</c>), or null.</param>
    public static ValidationMessage? CheckReach(decimal height, decimal threshold, string whatLabel, string? inputKey)
    {
        if (height <= threshold)
            return null;

        return new ValidationMessage
        {
            Severity = ValidationSeverity.Warning,
            Code = RuleCodes.ReachHigh,
            InputKey = inputKey,
            // Generic wording, not the story's "loaded tote": every plan shares this rule (ST-06 Questions #1).
            Message = $"{whatLabel} is at {InchFormatter.Format(height)}, above " +
                      $"{InchFormatter.Format(threshold)}: lifting things down from there will be awkward.",
            Values = new Dictionary<string, decimal>
            {
                [RuleValueKeys.Height] = height,
                [RuleValueKeys.Threshold] = threshold,
            },
        };
    }

    /// <summary>
    /// Warning <see cref="RuleCodes.TipRisk"/> when an unanchored build is tall for its base:
    /// <c>height / baseDepth &gt; maxRatio</c>. A base of zero (or less) has no footprint at all, so it
    /// always warns. An anchored build never warns: the anchor is the fix the message recommends.
    /// </summary>
    /// <param name="inputKey">The input that drives the height (e.g. <c>rows</c>), or null.</param>
    public static ValidationMessage? CheckTipOver(
        decimal height, decimal baseDepth, decimal maxRatio, bool isAnchored, string? inputKey)
    {
        if (isAnchored || !IsTooTallForBase(height, baseDepth, maxRatio))
            return null;

        return new ValidationMessage
        {
            Severity = ValidationSeverity.Warning,
            Code = RuleCodes.TipRisk,
            InputKey = inputKey,
            Message = $"At {InchFormatter.Format(height)} tall on a {InchFormatter.Format(baseDepth)} " +
                      "deep base, anchor it to the wall.",
            Values = new Dictionary<string, decimal>
            {
                [RuleValueKeys.Height] = height,
                [RuleValueKeys.BaseDepth] = baseDepth,
                [RuleValueKeys.MaxRatio] = maxRatio,
            },
        };
    }

    /// <summary>
    /// <c>height / baseDepth &gt; maxRatio</c>, without ever overflowing. Decimal arithmetic throws on
    /// overflow, so the comparison is arranged to keep every intermediate no larger than an input:
    /// dividing by a base of at least 1 can only shrink the height; for a base under 1, multiplying
    /// the ratio by it can only shrink the ratio (and <c>h / d &gt; r</c> ⇔ <c>h &gt; r × d</c> for d &gt; 0).
    /// Decimal keeps 28 significant digits, so a ratio over the limit by less than that precision
    /// (only possible with a 28-digit <paramref name="maxRatio"/>) counts as equal: accepted.
    /// </summary>
    private static bool IsTooTallForBase(decimal height, decimal baseDepth, decimal maxRatio)
    {
        if (baseDepth <= 0)
            return true;

        return baseDepth >= 1
            ? height / baseDepth > maxRatio
            : height > maxRatio * baseDepth;
    }

    /// <summary>
    /// How far over the ceiling, for the message. Says "less than 1/16"" rather than "0"" when the
    /// excess is too small to show, and "more than" the largest decimal instead of overflowing when a
    /// huge height meets a hugely negative ceiling (nonsense input, but rules never throw).
    /// </summary>
    private static string FormatExcess(decimal overallHeight, decimal ceiling)
    {
        if (ceiling < 0 && overallHeight > decimal.MaxValue + ceiling)
            return $"more than {InchFormatter.Format(decimal.MaxValue)}";

        var formatted = InchFormatter.Format(overallHeight - ceiling);
        return formatted == "0\"" ? "less than 1/16\"" : formatted;
    }
}
