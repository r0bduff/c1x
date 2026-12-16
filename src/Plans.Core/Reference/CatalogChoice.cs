using Plans.Core.Units;

namespace Plans.Core.Reference;

/// <summary>One line of a chosen catalog row's facts, already written out (CR-34): <c>Rim width</c>, <c>20 1/4"</c>.</summary>
public sealed record CatalogFact(string Label, string Text);

/// <summary>
/// The row a catalog input chose, with the facts the page shows under the choice (CR-34). The shared
/// reference code writes them, not the plan, so every plan using a catalog shows the same line.
/// </summary>
public sealed record CatalogChoice(string Id, string Name, IReadOnlyList<CatalogFact> Facts, string? Note)
{
    /// <summary>A tote's facts in the Cut style (PE-D23); the note only when the row was measured from a real tote.</summary>
    public static CatalogChoice For(ToteSpec tote) => new(
        tote.Id,
        tote.DisplayName,
        [
            new("Rim width", InchFormatter.Format(tote.RimWidth)),
            new("Depth", InchFormatter.Format(tote.Depth)),
            new("Height with lid", InchFormatter.Format(tote.HeightWithLid)),
        ],
        tote.Verified ? "Measured from a real tote" : null);
}
