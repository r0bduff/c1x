namespace Plans.Core.Reference;

/// <summary>Where to buy something: a store id (<c>home-depot</c>, <c>lowes</c>, <c>costco</c>) and its product link (CR-25).</summary>
public sealed record StoreLink(string Store, string Url);

/// <summary>
/// A price guess in cents and where to buy it, kept in the reference data (CR-25 Req 3). The guess
/// is dated in the database; the date never reaches the response. <see cref="Name"/> is what the
/// shopping list calls the item when the data names it ("2x4 8 ft"); otherwise the caller's name is used.
/// </summary>
public sealed record Offer(int PriceCents, IReadOnlyList<StoreLink> Links, string? Name = null);

/// <summary>A purchased item's catalog row (CR-25): its code is the plan's <c>HardwareItem.Code</c>; boxes are whole boxes of <see cref="BoxSize"/>.</summary>
public sealed record HardwareSpec(string Code, int? BoxSize, Offer Offer);
