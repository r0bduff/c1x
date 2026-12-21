namespace Plans.Core.Rules;

/// <summary>
/// The stable codes of the shared rules (ST-06 Req 4), in one place. The front end and saved
/// builds key on these strings, so they never change once released; reword the message instead.
/// </summary>
public static class RuleCodes
{
    /// <summary>The build reaches or passes the user's max height. A warning, shown as failed (CR-16).</summary>
    public const string CeilingExceeded = "CEILING_EXCEEDED";

    /// <summary>The build reaches or passes the user's max width. A warning, shown as failed (CR-16).</summary>
    public const string WidthExceeded = "WIDTH_EXCEEDED";

    /// <summary>Something the user must reach is above the plan's comfortable reach. A warning.</summary>
    public const string ReachHigh = "REACH_HIGH";

    /// <summary>The build is tall for its base and isn't anchored. A warning.</summary>
    public const string TipRisk = "TIP_RISK";

    /// <summary>The build crosses fewer than two usable stud centres. A blocking error.</summary>
    public const string StudsTooFew = "STUDS_TOO_FEW";
}

/// <summary>
/// The names under which the shared rules put their numbers in <c>ValidationMessage.Values</c>.
/// Stable for the same reason as <see cref="RuleCodes"/>: a client may read them.
/// </summary>
public static class RuleValueKeys
{
    /// <summary><see cref="RuleCodes.CeilingExceeded"/>: the build's overall height.</summary>
    public const string OverallHeight = "overallHeight";

    /// <summary><see cref="RuleCodes.CeilingExceeded"/>: the ceiling it was checked against.</summary>
    public const string CeilingHeight = "ceilingHeight";

    /// <summary><see cref="RuleCodes.WidthExceeded"/>: the build's overall width.</summary>
    public const string OverallWidth = "overallWidth";

    /// <summary><see cref="RuleCodes.WidthExceeded"/>: the max width it was checked against.</summary>
    public const string MaxWidth = "maxWidth";

    /// <summary><see cref="RuleCodes.ReachHigh"/> and <see cref="RuleCodes.TipRisk"/>: the height checked.</summary>
    public const string Height = "height";

    /// <summary><see cref="RuleCodes.ReachHigh"/>: the plan's reach limit.</summary>
    public const string Threshold = "threshold";

    /// <summary><see cref="RuleCodes.TipRisk"/>: the depth of the base, front to back.</summary>
    public const string BaseDepth = "baseDepth";

    /// <summary><see cref="RuleCodes.TipRisk"/>: the plan's largest safe height-to-depth ratio.</summary>
    public const string MaxRatio = "maxRatio";
}
