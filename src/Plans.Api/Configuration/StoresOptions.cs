namespace Plans.Api.Configuration;

/// <summary>
/// The affiliate tag of each store (CR-25 Req 5), set in the environment as <c>Stores__HomeDepot__Tag</c>
/// and <c>Stores__Lowes__Tag</c>. Never written in the reference data; with no tag the links stay plain.
/// </summary>
public sealed class StoresOptions
{
    public StoreOptions HomeDepot { get; set; } = new();

    public StoreOptions Lowes { get; set; } = new();
}

public sealed class StoreOptions
{
    public string? Tag { get; set; }
}
