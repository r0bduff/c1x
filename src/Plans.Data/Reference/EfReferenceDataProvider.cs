using Microsoft.EntityFrameworkCore;
using Plans.Core.Reference;

namespace Plans.Data.Reference;

/// <summary>
/// The database-backed <see cref="IReferenceDataProvider"/> (ST-07 Req 5): reads the tote and
/// lumber rows from PostgreSQL and hands them to the engine as Core's plain specs. Active lists
/// leave retired rows out; lookups by id include them (PE-D12).
/// </summary>
/// <remarks>
/// Rows only change through a migration, which means a new release and a restart, so they are
/// read <b>once</b>, on first use (the app warms this at startup), and served from memory for
/// the life of the process (Req 9). A failed read isn't remembered: the next call tries again.
/// Registered as a singleton; safe to call from many requests at once.
/// </remarks>
public sealed class EfReferenceDataProvider : IReferenceDataProvider
{
    private readonly Func<ReferenceRows> _load;
    private readonly ToolCatalog? _tools;
    private readonly Lock _gate = new();
    private Snapshot? _snapshot;

    public EfReferenceDataProvider(IDbContextFactory<PlansDbContext> contextFactory, ToolCatalog? tools = null)
        : this(() => LoadRows(contextFactory), tools)
    {
    }

    /// <summary>For tests: supply the rows directly instead of reading a database.</summary>
    internal EfReferenceDataProvider(Func<ReferenceRows> load, ToolCatalog? tools = null)
    {
        _load = load;
        _tools = tools;
    }

    public ToolSpec? ToolById(string id) => _tools?.Find(id)?.Spec;

    public IReadOnlyList<ToteSpec> ActiveTotes() => Current.ActiveTotes;

    public ToteSpec? ToteById(string id) => Current.TotesById.GetValueOrDefault(id);

    public IReadOnlyList<StockSpec> ActiveStock() => Current.ActiveStock;

    public StockSpec? StockById(string id) => Current.StockById.GetValueOrDefault(id);

    public HardwareSpec? HardwareById(string code) => Current.HardwareByCode.GetValueOrDefault(code);

    private Snapshot Current
    {
        get
        {
            if (Volatile.Read(ref _snapshot) is { } loaded)
                return loaded;

            lock (_gate)
            {
                if (_snapshot is null)
                    Volatile.Write(ref _snapshot, Snapshot.From(_load()));
                return _snapshot!;
            }
        }
    }

    // Read-only, untracked queries: nothing read here can be saved back (ST-07.AC5).
    private static ReferenceRows LoadRows(IDbContextFactory<PlansDbContext> contextFactory)
    {
        using var db = contextFactory.CreateDbContext();
        var totes = db.ToteModels.AsNoTracking().ToList();
        var stock = db.LumberStock.AsNoTracking().Include(s => s.Lengths).ToList();
        var hardware = db.HardwareProducts.AsNoTracking().ToList();
        return new ReferenceRows(totes, stock) { Hardware = hardware };
    }

    /// <summary>Everything the provider serves, built once from the rows.</summary>
    private sealed class Snapshot
    {
        public required IReadOnlyList<ToteSpec> ActiveTotes { get; init; }
        public required Dictionary<string, ToteSpec> TotesById { get; init; }
        public required IReadOnlyList<StockSpec> ActiveStock { get; init; }
        public required Dictionary<string, StockSpec> StockById { get; init; }
        public required Dictionary<string, HardwareSpec> HardwareByCode { get; init; }

        public static Snapshot From(ReferenceRows rows)
        {
            // Catalog order: the order rows were added (CR-11 keeps Greenmade first), then ordinal id,
            // so lists come out the same on every machine and database collation.
            var totes = rows.Totes.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id, StringComparer.Ordinal).ToList();
            var stock = rows.Stock.OrderBy(s => s.Id, StringComparer.Ordinal).ToList();

            return new Snapshot
            {
                ActiveTotes = [.. totes.Where(t => !t.Retired).Select(ToSpec)],
                TotesById = totes.ToDictionary(t => t.Id, ToSpec, StringComparer.Ordinal),
                ActiveStock = [.. stock.Where(s => !s.Retired).Select(ToSpec)],
                StockById = stock.ToDictionary(s => s.Id, ToSpec, StringComparer.Ordinal),
                HardwareByCode = rows.Hardware.ToDictionary(h => h.Id, ToSpec, StringComparer.Ordinal),
            };
        }
    }

    // The table has no display name for totes, so it's composed: "Greenmade 27 gal (Costco)".
    private static ToteSpec ToSpec(ToteModel row) => new()
    {
        Id = row.Id,
        DisplayName = $"{row.Brand} {row.Model} ({row.Store})",
        Brand = row.Brand,
        Model = row.Model,
        Store = row.Store,
        NominalGallons = Trim(row.NominalGallons),
        RimWidth = Trim(row.RimWidth),
        Depth = Trim(row.Depth),
        HeightWithLid = Trim(row.HeightWithLid),
        LipHeight = Trim(row.LipHeight),
        RimThickness = Trim(row.RimThickness),
        Verified = row.Verified,
        Offer = row is { PriceCents: { } cents, ProductUrl: { Length: > 0 } url }
            ? new Offer(cents, [new StoreLink(StoreId(row.Store), url)])
            : null,
    };

    // "Costco" -> "costco", "Home Depot" -> "home-depot": the store id a link carries.
    private static string StoreId(string store) => store.Trim().ToLowerInvariant().Replace("'", "").Replace(' ', '-');

    // A hardware row with no price (0 cents) is still served: the shopping list names it as unpriced, unless it is
    // the one item listed by the feet needed (CR-37).
    private static HardwareSpec ToSpec(HardwareProduct row) =>
        new(row.Id, row.BoxSize, new Offer(row.PriceCents, StoreLinks(row.HomeDepotUrl, row.LowesUrl)));

    // Both stores or none: a line with one store would break the Home Depot / Lowe's toggle.
    private static IReadOnlyList<StoreLink> StoreLinks(string? homeDepot, string? lowes) =>
        string.IsNullOrWhiteSpace(homeDepot) || string.IsNullOrWhiteSpace(lowes)
            ? []
            : [new StoreLink("home-depot", homeDepot), new StoreLink("lowes", lowes)];

    private static StockSpec ToSpec(LumberStock row) => new()
    {
        Id = row.Id,
        DisplayName = row.DisplayName,
        ActualThickness = Trim(row.ActualThickness),
        ActualWidth = Trim(row.ActualWidth),
        Treated = row.Treated,
        Kind = row.Kind,
        Glazing = row.Glazing,
        LengthsAvailable = [.. row.Lengths.Select(l => Trim(l.Length)).Order()],
        Offers = row.Lengths
            .Where(l => l.PriceCents is > 0 && StoreLinks(l.HomeDepotUrl, l.LowesUrl).Count > 0)
            .ToDictionary(l => Trim(l.Length), l => new Offer(l.PriceCents!.Value, StoreLinks(l.HomeDepotUrl, l.LowesUrl), l.ShopName)),
    };

    // PostgreSQL numeric(8,4) returns 20.2500 for 20.25. The value is equal, but it prints and
    // serializes with the zeros, so specs (and the reference snapshot built from them) would
    // differ from the same values written in code. Dividing by 1.000…0 gives the smallest scale.
    private static decimal Trim(decimal value) => value / 1.000000000000000000000000000000000m;
}

/// <summary>The raw rows <see cref="EfReferenceDataProvider"/> builds its specs from.</summary>
internal sealed record ReferenceRows(IReadOnlyList<ToteModel> Totes, IReadOnlyList<LumberStock> Stock)
{
    public IReadOnlyList<HardwareProduct> Hardware { get; init; } = [];
}
