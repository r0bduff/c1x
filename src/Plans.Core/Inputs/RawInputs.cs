namespace Plans.Core.Inputs;

/// <summary>
/// Inputs exactly as the browser sent them (URL query or JSON body): text, not yet trusted.
/// Repeating groups arrive as a list of items, each its own string map.
/// </summary>
public sealed record RawInputs
{
    private static readonly IReadOnlyDictionary<string, string> NoValues = new Dictionary<string, string>();
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> NoGroups =
        new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>();

    /// <summary>Nothing sent: every input gets its default.</summary>
    public static RawInputs Empty { get; } = new();

    /// <summary>Single values by input key, e.g. <c>gap → "0.8"</c>.</summary>
    public IReadOnlyDictionary<string, string> Values { get; init; } = NoValues;

    /// <summary>Repeating-group items by group key, e.g. <c>drawers → [{height: "4"}, …]</c>.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> Groups { get; init; } = NoGroups;
}
