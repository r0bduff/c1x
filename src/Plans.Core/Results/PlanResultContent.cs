namespace Plans.Core.Results;

/// <summary>One fact for At a glance, which can replace the plan's usual value for that key.</summary>
public sealed record GlanceFact(string Key, string Value, string? Note = null);

/// <summary>One sentence for the parts that share a job, in build order.</summary>
public sealed class AssemblyNote(IEnumerable<string> letters, string text)
{
    public IReadOnlyList<string> Letters { get; } = Immutable.Copy(letters);

    public string Text { get; } = text;
}
