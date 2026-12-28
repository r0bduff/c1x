using Plans.Core.Results;
using Plans.Core.Units;

namespace Plans.Core.Rules;

/// <summary>
/// Fit and safety checks most plans share (design doc §5.4, ST-06), so every plan words the same
/// problem the same way. Each rule is a pure function: the plan supplies the numbers and its own
/// limits (PE-D13), the rule supplies the check, with a title, detail and ready-to-show message.
/// Every rule answers every time, with a <see cref="ValidationSeverity.Pass"/> when all is well (CR-16 Req 3).
/// </summary>
/// <remarks>
/// Rules never throw, for any decimal input (PE-D14: validation returns data). Lengths in messages
/// go through <see cref="InchFormatter"/>, like every length shown to a user (PE-D5, PE-D33).
/// </remarks>
public static class SharedRules
{
    /// <summary>Requires two or more stud centres, as counted by the shared wall inputs (CR-32).</summary>
    public static ValidationMessage CheckStudsHit(int count)
    {
        var tooFew = count < 2;
        return new ValidationMessage
        {
            Severity = tooFew ? ValidationSeverity.Error : ValidationSeverity.Pass,
            Code = RuleCodes.StudsTooFew,
            Title = tooFew ? "Too few studs" : "Crosses at least two studs",
            Message = count switch
            {
                < 1 => "This doesn't land on any studs. Make it wider or move it so it crosses at least two.",
                1 => "This lands on 1 stud. Make it wider or move it so it crosses at least two.",
                _ => $"This lands on {count} studs.",
            },
            Values = new Dictionary<string, decimal> { ["studsHit"] = count },
        };
    }

    /// <summary>
    /// The size-within-limit check, for a max height (<see cref="Axis.Y"/>) or a max width
    /// (<see cref="Axis.X"/>). A size that reaches or passes the limit is a <see cref="ValidationSeverity.Warning"/>
    /// shown as <see cref="CheckStatus.Fail"/>: never an error, so the build still draws (CR-16 Req 4,
    /// Robert 2026-12-12: "warn only", "hits or exceeds", no margin). Code <see cref="RuleCodes.CeilingExceeded"/>
    /// for height, <see cref="RuleCodes.WidthExceeded"/> for width. Below the limit, or with no limit
    /// given (the input is optional), it passes. The check carries the limit whenever one is given.
    /// </summary>
    /// <param name="limitLabel">The limit input's own label, e.g. "Max height".</param>
    /// <param name="inputKey">The input the check points at (usually the limit input), or null.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="axis"/> is Z: a limit is a height or a width.</exception>
    /// <param name="fix">The plan's way to clear a failed check (CR-26), asked only when the size is at or over the limit; null for none.</param>
    public static ValidationMessage CheckSizeLimit(
        decimal size, decimal? limit, Axis axis, string limitLabel, string? inputKey, Func<CheckFix?>? fix = null)
    {
        var (code, sizeKey, limitKey, measure, limitName, okTitle, failTitle) = axis switch
        {
            Axis.Y => (RuleCodes.CeilingExceeded, RuleValueKeys.OverallHeight, RuleValueKeys.CeilingHeight,
                "tall", "ceiling", "Fits under your ceiling", "Too tall for your ceiling"),
            Axis.X => (RuleCodes.WidthExceeded, RuleValueKeys.OverallWidth, RuleValueKeys.MaxWidth,
                "wide", "space", "Fits your width", "Too wide for your space"),
            _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, "A size limit is a height (Y) or a width (X)."),
        };

        if (limit is not { } max)
        {
            var notSet = $"No {limitLabel.ToLowerInvariant()} set";
            return new ValidationMessage
            {
                Severity = ValidationSeverity.Pass,
                Code = code,
                InputKey = inputKey,
                Title = notSet,
                Detail = notSet,
                Message = $"{notSet}.",
                Values = new Dictionary<string, decimal> { [sizeKey] = size },
            };
        }

        var values = new Dictionary<string, decimal> { [sizeKey] = size, [limitKey] = max };
        var limitCheck = new CheckLimit(axis, max, InchFormatter.Format(max), limitLabel);

        if (size < max)
        {
            var spare = Difference(max, size);
            return new ValidationMessage
            {
                Severity = ValidationSeverity.Pass,
                Code = code,
                InputKey = inputKey,
                Title = okTitle,
                Detail = $"{spare} to spare",
                Message = $"{InchFormatter.Format(size)} {measure}, under your {limitName} of " +
                          $"{InchFormatter.Format(max)}: {spare} to spare.",
                Values = values,
                Limit = limitCheck,
            };
        }

        if (size == max)
            return new ValidationMessage
            {
                Severity = ValidationSeverity.Warning,
                Status = CheckStatus.Fail,
                Code = code,
                InputKey = inputKey,
                Title = failTitle,
                Detail = "Right at the limit",
                Message = $"{InchFormatter.Format(size)} {measure}: right at your {(axis == Axis.Y ? limitName : limitLabel.ToLowerInvariant())} of {InchFormatter.Format(max)}.",
                Values = values,
                Limit = limitCheck,
                Fix = fix?.Invoke(),
            };

        var over = Difference(size, max);
        return new ValidationMessage
        {
            Severity = ValidationSeverity.Warning,
            Status = CheckStatus.Fail,
            Code = code,
            InputKey = inputKey,
            Title = failTitle,
            Detail = $"{over} over",
            Message = $"{InchFormatter.Format(size)} {measure}, but your {limitName} is " +
                      $"{InchFormatter.Format(max)}: {over} too {measure}.",
            Values = values,
            Limit = limitCheck,
            Fix = fix?.Invoke(),
        };
    }

    /// <summary>
    /// Warning <see cref="RuleCodes.ReachHigh"/> when <paramref name="height"/> is above the plan's
    /// <paramref name="threshold"/>; otherwise a pass. Being exactly at the threshold is fine.
    /// </summary>
    /// <param name="whatLabel">What is that high, as the message should start, e.g. "Top row rail".</param>
    /// <param name="inputKey">The input that drives the height (e.g. <c>rows</c>), or null.</param>
    public static ValidationMessage CheckReach(decimal height, decimal threshold, string whatLabel, string? inputKey)
    {
        var values = new Dictionary<string, decimal>
        {
            [RuleValueKeys.Height] = height,
            [RuleValueKeys.Threshold] = threshold,
        };

        if (height <= threshold)
            return new ValidationMessage
            {
                Severity = ValidationSeverity.Pass,
                Code = RuleCodes.ReachHigh,
                InputKey = inputKey,
                Title = $"{whatLabel} in easy reach",
                Detail = $"At {InchFormatter.Format(height)}, within {InchFormatter.Format(threshold)}",
                Message = $"{whatLabel} is at {InchFormatter.Format(height)}, within {InchFormatter.Format(threshold)}.",
                Values = values,
            };

        return new ValidationMessage
        {
            Severity = ValidationSeverity.Warning,
            Code = RuleCodes.ReachHigh,
            InputKey = inputKey,
            Title = $"{whatLabel} needs a step stool",
            Detail = $"At {InchFormatter.Format(height)}, above {InchFormatter.Format(threshold)}",
            // Generic wording, not the story's "loaded tote": every plan shares this rule (ST-06 Questions #1).
            Message = $"{whatLabel} is at {InchFormatter.Format(height)}, above " +
                      $"{InchFormatter.Format(threshold)}: lifting things down from there will be awkward.",
            Values = values,
        };
    }

    /// <summary>
    /// Warning <see cref="RuleCodes.TipRisk"/> when an unanchored build is tall for its base:
    /// <c>height / baseDepth &gt; maxRatio</c>. A base of zero (or less) has no footprint at all, so it
    /// always warns. An anchored build always passes, with a note saying so: the anchor is the fix the
    /// warning recommends.
    /// </summary>
    /// <param name="inputKey">The input that drives the height (e.g. <c>rows</c>), or null.</param>
    public static ValidationMessage CheckTipOver(
        decimal height, decimal baseDepth, decimal maxRatio, bool isAnchored, string? inputKey)
    {
        var values = new Dictionary<string, decimal>
        {
            [RuleValueKeys.Height] = height,
            [RuleValueKeys.BaseDepth] = baseDepth,
            [RuleValueKeys.MaxRatio] = maxRatio,
        };
        var sizes = $"{InchFormatter.Format(height)} tall on a {InchFormatter.Format(baseDepth)} deep base";

        if (isAnchored)
            return new ValidationMessage
            {
                Severity = ValidationSeverity.Pass,
                Code = RuleCodes.TipRisk,
                InputKey = inputKey,
                Title = "Won't tip",
                Detail = "Anchored to the wall",
                Message = "Anchored to the wall, so it won't tip.",
                Values = values,
            };

        if (!IsTooTallForBase(height, baseDepth, maxRatio))
            return new ValidationMessage
            {
                Severity = ValidationSeverity.Pass,
                Code = RuleCodes.TipRisk,
                InputKey = inputKey,
                Title = "Won't tip",
                Detail = sizes,
                Message = $"At {sizes}, it stands on its own.",
                Values = values,
            };

        return new ValidationMessage
        {
            Severity = ValidationSeverity.Warning,
            Code = RuleCodes.TipRisk,
            InputKey = inputKey,
            Title = "Could tip over",
            Detail = sizes,
            Message = $"At {sizes}, anchor it to the wall.",
            Values = values,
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
    /// <paramref name="larger"/> − <paramref name="smaller"/>, for a message. Exactly equal is <c>0"</c>
    /// (at the limit); a difference too small to show says "less than 1/16"" rather than a misleading
    /// <c>0"</c>; and a difference beyond the largest decimal (nonsense input, but rules never throw)
    /// says "more than" it instead of overflowing.
    /// </summary>
    private static string Difference(decimal larger, decimal smaller)
    {
        if (smaller < 0 && larger > decimal.MaxValue + smaller)
            return $"more than {InchFormatter.Format(decimal.MaxValue)}";
        if (larger == smaller)
            return InchFormatter.Format(0m);

        var formatted = InchFormatter.Format(larger - smaller);
        return formatted == "0\"" ? "less than 1/16\"" : formatted;
    }
}
