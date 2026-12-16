namespace Plans.Core.Engine;

/// <summary>
/// A size a visitor can start from on the plan page (CR-26): a name, the short text for its pill,
/// and only the inputs that make the size. The page keeps every other value. Separate from
/// <see cref="ShowcasePreset"/>, which is for the home page and plans list.
/// </summary>
public sealed record CommonSize
{
    /// <summary>Short name, e.g. "Closet".</summary>
    public required string Name { get; init; }

    /// <summary>The pill's text, plain ASCII like all API text (PE-D26), e.g. "3 x 4, 12 totes".</summary>
    public required string Label { get; init; }

    /// <summary>Input values by key, as a URL would carry them. Each entry must normalize without errors (the plan's tests check).</summary>
    public required IReadOnlyDictionary<string, string> Inputs { get; init; }
}
