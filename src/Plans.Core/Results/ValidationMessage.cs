namespace Plans.Core.Results;

/// <summary>Errors block generation; warnings and passes don't (PE-D14, CR-16 Req 4).</summary>
public enum ValidationSeverity
{
    Error,
    Warning,

    /// <summary>The check was made and is fine (CR-16 Req 2). Listed in the checks, never in validation.</summary>
    Pass,
}

/// <summary>How a check shows on the plan page (CR-16 Req 4): chosen by the rule, separate from severity.</summary>
public enum CheckStatus
{
    Ok,
    Warn,
    Fail,
}

/// <summary>
/// The limit a size check was measured against (CR-16 Req 1, PE-D29), so the page and drawings can
/// draw the limit box or line from the checks alone.
/// </summary>
/// <param name="Axis"><see cref="Axis.Y"/> for a height limit, <see cref="Axis.X"/> for a width limit.</param>
/// <param name="Value">The limit, in inches.</param>
/// <param name="ValueText">The limit as the engine's inch formatter writes it, e.g. <c>100"</c> (PE-D33).</param>
/// <param name="Label">The limit input's own label, e.g. "Max height".</param>
public sealed record CheckLimit(Axis Axis, decimal Value, string ValueText, string Label);

/// <summary>
/// One check a plan made, returned as data and never thrown (PE-D14, ST-03 Req 1). Since CR-16 a plan
/// returns every check, passes included: the passes make the checks list, the rest are also validation.
/// </summary>
public sealed record ValidationMessage
{
    private readonly IReadOnlyDictionary<string, decimal> _values = new Dictionary<string, decimal>().AsReadOnly();
    private readonly CheckStatus? _status;

    public required ValidationSeverity Severity { get; init; }

    /// <summary>Stable UPPER_SNAKE code, e.g. <c>REACH_HIGH</c>.</summary>
    public required string Code { get; init; }

    /// <summary>The input the message is about, or null for the build as a whole.</summary>
    public string? InputKey { get; init; }

    public required string Message { get; init; }

    /// <summary>The numbers involved, by name (e.g. <c>topRail</c> → 74.375). Copied on construction.</summary>
    public IReadOnlyDictionary<string, decimal> Values
    {
        get => _values;
        init => _values = Immutable.Copy(value);
    }

    /// <summary>
    /// How the check shows. Unless the rule sets it: <see cref="ValidationSeverity.Pass"/> → ok,
    /// <see cref="ValidationSeverity.Warning"/> → warn, <see cref="ValidationSeverity.Error"/> → fail.
    /// A status the rule set is kept by <c>with { Severity = … }</c>. Equality compares the resulting
    /// status, so a set <c>Fail</c> equals a <c>Fail</c> that came from an error's severity (DF-003).
    /// </summary>
    public CheckStatus Status
    {
        get => _status ?? Severity switch
        {
            ValidationSeverity.Pass => CheckStatus.Ok,
            ValidationSeverity.Warning => CheckStatus.Warn,
            _ => CheckStatus.Fail,
        };
        init => _status = value;
    }

    /// <summary>A short plain statement, e.g. "Fits under your ceiling"; null when the plan gave none.</summary>
    public string? Title { get; init; }

    /// <summary>The numbers in words, e.g. <c>3" to spare</c>; null when the plan gave none.</summary>
    public string? Detail { get; init; }

    /// <summary>A declared drawing view id the check is drawn in (CR-15), or null.</summary>
    public string? View { get; init; }

    /// <summary>The limit a size check measured against; null for every other check.</summary>
    public CheckLimit? Limit { get; init; }

    /// <summary>A one-tap fix that clears this check, set by the plan's own rule (CR-26); null on a pass and when none would clear it.</summary>
    public CheckFix? Fix { get; init; }

    // The synthesized equality would compare the private nullable _status field (DF-003 AC4).
    public bool Equals(ValidationMessage? other) =>
        other is not null && Severity == other.Severity && Code == other.Code && InputKey == other.InputKey
        && Message == other.Message && Equals(Values, other.Values) && Status == other.Status
        && Title == other.Title && Detail == other.Detail && View == other.View && Equals(Limit, other.Limit)
        && Equals(Fix, other.Fix);

    public override int GetHashCode() =>
        HashCode.Combine(Severity, Code, InputKey, Message, Values, Status, HashCode.Combine(Title, Detail, View, Limit, Fix));
}
