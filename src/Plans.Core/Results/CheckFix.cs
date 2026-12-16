namespace Plans.Core.Results;

/// <summary>
/// A one-tap fix a plan attaches to a check it knows how to clear (CR-26): configuring again with
/// <see cref="Inputs"/> clears that check without making the build fail. The plan's own rule works
/// it out, so the page never has to.
/// </summary>
/// <param name="Text">One sentence saying what changes, e.g. <c>Drop to 4 rows to clear your 84" ceiling.</c></param>
/// <param name="Label">The pill's two or three words, e.g. <c>Drop a row</c>.</param>
/// <param name="Inputs">The input values to set, by key, as a URL would carry them.</param>
public sealed record CheckFix(string Text, string Label, IReadOnlyDictionary<string, string> Inputs)
{
    // A dictionary compares by reference, which would make two equal fixes unequal.
    public bool Equals(CheckFix? other) =>
        other is not null && Text == other.Text && Label == other.Label
        && Inputs.Count == other.Inputs.Count && Inputs.All(p => other.Inputs.TryGetValue(p.Key, out var v) && v == p.Value);

    public override int GetHashCode() => HashCode.Combine(Text, Label, Inputs.Count);
}
