namespace Plans.Core.Engine;

/// <summary>
/// An example build a plan wants shown off (CR-10), e.g. on the home page: a display name and
/// the inputs that produce it. Inputs are text, exactly as a URL would carry them, and any left
/// out take their default. They must be exact (no error and no notice when configured), which a
/// test over every registered plan proves.
/// </summary>
public sealed record ShowcasePreset
{
    /// <summary>The most presets one plan may declare.</summary>
    public const int MaxPerPlan = 4;

    /// <summary>The longest <see cref="Name"/>.</summary>
    public const int MaxNameLength = 40;

    /// <summary>1 to <see cref="MaxNameLength"/> characters, no spaces at either end, unique within the plan.</summary>
    public required string Name { get; init; }

    /// <summary>Input values by key, e.g. <c>bays → "4"</c>. Repeating groups can't be preset yet.</summary>
    public required IReadOnlyDictionary<string, string> Inputs { get; init; }
}
