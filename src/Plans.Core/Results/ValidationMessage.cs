namespace Plans.Core.Results;

/// <summary>Errors block generation; warnings don't (PE-D14).</summary>
public enum ValidationSeverity
{
    Error,
    Warning,
}

/// <summary>
/// A validation result returned as data, never thrown (PE-D14, ST-03 Req 1).
/// </summary>
public sealed record ValidationMessage
{
    private readonly IReadOnlyDictionary<string, decimal> _values = new Dictionary<string, decimal>().AsReadOnly();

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
}
