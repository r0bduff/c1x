using Plans.Api.Configuration;
using Plans.Core.Reference;
using Plans.Core.Shopping;

namespace Plans.Api.Contracts;

/// <summary>How a shopping line is counted.</summary>
public enum ShoppingUnitDto
{
    Each,
    Box,
    Feet,
}

/// <summary>Where to buy a line: <c>store</c> is <c>home-depot</c>, <c>lowes</c>, or another store id for a reference item.</summary>
public sealed record StoreLinkDto(string Store, string Url);

/// <summary>One thing to buy: <c>priceEach</c> is a price guess in cents (CR-25), null on a line with no price (CR-37).</summary>
public sealed record ShoppingLineDto(
    string Id, string Item, string? Use, int Quantity, ShoppingUnitDto Unit, int? PriceEach, IReadOnlyList<StoreLinkDto> Links);

/// <summary><c>materials</c> (boards, sheets, hardware) or <c>reference</c> (items you hold, like totes, with a note such as "Skip if you have totes").</summary>
public sealed record ShoppingGroupDto(string Key, string Title, string? Note, IReadOnlyList<ShoppingLineDto> Lines);

/// <summary>
/// What to buy and roughly what it costs (CR-25). <c>estimate</c> is the materials lines in cents, reference
/// items left out; <c>affiliate</c> is true only when the store links carry C1X's affiliate tag.
/// </summary>
public sealed record ShoppingDto(IReadOnlyList<ShoppingGroupDto> Groups, int Estimate, bool Affiliate)
{
    public static ShoppingDto From(ShoppingList list, StoresOptions stores)
    {
        var tags = new Dictionary<string, string?>
        {
            ["home-depot"] = stores.HomeDepot.Tag,
            ["lowes"] = stores.Lowes.Tag,
        };
        var tagged = false;

        StoreLinkDto Link(StoreLink link)
        {
            if (!tags.TryGetValue(link.Store, out var tag) || string.IsNullOrWhiteSpace(tag))
                return new(link.Store, link.Url);
            tagged = true;
            return new(link.Store, $"{link.Url}{(link.Url.Contains('?') ? '&' : '?')}tag={Uri.EscapeDataString(tag)}");
        }

        var groups = list.Groups.Select(g => new ShoppingGroupDto(g.Key, g.Title, g.Note, [.. g.Lines.Select(l => new ShoppingLineDto(
            l.Id, l.Item, l.Use, l.Quantity, Unit(l.Unit), l.PriceEach,
            [.. l.Links.Select(Link)]))])).ToList();
        return new(groups, list.Estimate, tagged);
    }

    private static ShoppingUnitDto Unit(ShoppingUnit unit) => unit switch
    {
        ShoppingUnit.Each => ShoppingUnitDto.Each,
        ShoppingUnit.Box => ShoppingUnitDto.Box,
        ShoppingUnit.Feet => ShoppingUnitDto.Feet,
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null),
    };
}
