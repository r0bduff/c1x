using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Shopping;

/// <summary>How a shopping line is counted (CR-25 Req 1).</summary>
public enum ShoppingUnit
{
    Each,
    Box,

    /// <summary>A length needed, in whole feet (<c>ft</c>), sold however the store sells it (CR-37).</summary>
    Feet,
}

/// <summary>
/// One thing to buy: <paramref name="Quantity"/> of it at <paramref name="PriceEach"/> cents (null: no price, left out
/// of the estimate), with where to buy it.
/// </summary>
public sealed record ShoppingLine(string Id, string Item, string? Use, int Quantity, ShoppingUnit Unit, int? PriceEach, IReadOnlyList<StoreLink> Links);

/// <summary>A titled run of lines: <c>materials</c> (bought) or <c>reference</c> (held, not cut, like totes).</summary>
public sealed record ShoppingGroup(string Key, string Title, string? Note, IReadOnlyList<ShoppingLine> Lines);

/// <summary>The build's shopping list (CR-25). <see cref="Estimate"/> is the materials group only: reference items are "skip if you have them".</summary>
public sealed record ShoppingList(IReadOnlyList<ShoppingGroup> Groups)
{
    public const string MaterialsKey = "materials";

    public int Estimate => Groups.Where(g => g.Key == MaterialsKey).SelectMany(g => g.Lines).Sum(l => l.Quantity * (l.PriceEach ?? 0));
}

/// <summary>
/// What a plan says about its own shopping list (CR-25): the title and note of its reference group
/// ("Totes", "Skip if you have totes") and what each stock or hardware code is for.
/// </summary>
public sealed record ShoppingText(string ReferenceTitle, string? ReferenceNote, IReadOnlyDictionary<string, string> Uses)
{
    public static ShoppingText Default { get; } = new("Items you may already have", "Skip if you have them", new Dictionary<string, string>());
}

/// <summary>
/// Makes the shopping list from what the engine already worked out: the buy list, the hardware and
/// the reference parts. It invents no line (CR-25 Req 2).
/// </summary>
public static class ShoppingListBuilder
{
    /// <summary>The only item allowed no price: its line shows the feet needed and the store links (CR-37 Req 3).</summary>
    public const string FeetNeededCode = "foam-weatherstrip";

    /// <exception cref="InvalidOperationException">
    /// A stock length, hardware code or reference item has no price or no store link in the reference
    /// data (<see cref="FeetNeededCode"/> needs only the links). The message names it, so a plan's tests fail before
    /// it ships a line with no price (Req 6).
    /// </exception>
    public static ShoppingList Build(string planId, ShoppingText text, BoardLayout layout, PlanResult result,
        ReferenceValues reference, IReferenceDataProvider data)
    {
        string? UseOf(string id) => text.Uses.GetValueOrDefault(id);

        var materials = new List<ShoppingLine>();
        foreach (var buy in layout.BuyList)
        {
            var spec = reference.GetStock(buy.Stock);
            var offer = Priced(planId, $"stock \"{buy.Stock}\" at {buy.Length}\"", spec.Offers.GetValueOrDefault(buy.Length));
            materials.Add(new(LumberId(buy), offer.Name ?? spec.DisplayName, UseOf(buy.Stock), buy.Count, ShoppingUnit.Each, offer.PriceCents, offer.Links));
        }

        foreach (var item in result.Hardware)
        {
            var spec = data.HardwareById(item.Code);
            if (item is { Code: FeetNeededCode, Unit: HardwareUnit.Feet } && spec is { Offer.Links.Count: > 0 })
            {
                materials.Add(new(item.Code, item.Name, UseOf(item.Code), item.Quantity, ShoppingUnit.Feet, null, spec.Offer.Links));
                continue;
            }

            var offer = Priced(planId, $"hardware \"{item.Code}\"", spec?.Offer);
            materials.Add(spec!.BoxSize is { } size
                ? new(item.Code, $"{item.Name}, box of {size}", UseOf(item.Code), (item.Quantity + size - 1) / size, ShoppingUnit.Box, offer.PriceCents, offer.Links)
                : new(item.Code, item.Name, UseOf(item.Code), item.Quantity, ShoppingUnit.Each, offer.PriceCents, offer.Links));
        }

        var groups = new List<ShoppingGroup> { new(ShoppingList.MaterialsKey, "Lumber and hardware", null, materials) };

        // A custom tote has no catalog row, so there is nothing to buy: only totes the reference data resolved.
        var totes = reference.Totes.Values.DistinctBy(t => t.Id).ToDictionary(t => t.Id, StringComparer.Ordinal);
        var held = new List<ShoppingLine>();
        foreach (var byStock in result.Parts.Where(p => p.Role == PartRole.Reference && totes.ContainsKey(p.Stock)).GroupBy(p => p.Stock, StringComparer.Ordinal))
        {
            var tote = totes[byStock.Key];
            var offer = Priced(planId, $"tote \"{tote.Id}\"", tote.Offer);
            // A group of parts is one item (PlanResult.QuantityOf).
            var quantity = byStock.Count(p => p.Group is null) + byStock.Where(p => p.Group is not null).Select(p => p.Group).Distinct(StringComparer.Ordinal).Count();
            held.Add(new(tote.Id, tote.DisplayName, null, quantity, ShoppingUnit.Each, offer.PriceCents, offer.Links));
        }
        if (held.Count > 0)
            groups.Add(new("reference", text.ReferenceTitle, text.ReferenceNote, held));

        return new(groups);
    }

    /// <summary>Stock and length in inches (<c>2x4@96</c>): a typed price belongs to one item, not every length of a stock (DF-006).</summary>
    public static string LumberId(BuyLine buy) => $"{buy.Stock}@{buy.Length.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)}";

    private static Offer Priced(string planId, string what, Offer? offer) =>
        offer is { PriceCents: > 0, Links.Count: > 0 }
            ? offer
            : throw new InvalidOperationException($"{planId}: {what} has no price or store link in the reference data.");
}
