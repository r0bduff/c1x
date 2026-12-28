namespace Plans.Core.Inputs;

/// <summary>Inputs exactly as the browser sent them (URL query or JSON body): text, not yet trusted.</summary>
public sealed record RawInputs
{
    private static readonly IReadOnlyDictionary<string, string> NoValues = new Dictionary<string, string>();

    /// <summary>Nothing sent: every input gets its default.</summary>
    public static RawInputs Empty { get; } = new();

    /// <summary>Values by input key, e.g. <c>gap → "0.8"</c>.</summary>
    public IReadOnlyDictionary<string, string> Values { get; init; } = NoValues;
}
