using Plans.Core.Reference;

namespace Plans.Core.Tests.Engine;

/// <summary>
/// Reference data held in memory, for tests (ST-05 Req 6, AC10): no database. Behaves like the
/// real provider (ST-07): active lists leave retired rows out, lookups by id include them.
/// Public so the API tests (ST-08) can use it too.
/// </summary>
public sealed class InMemoryReferenceDataProvider : IReferenceDataProvider
{
    private readonly IReadOnlyList<ToteSpec> _activeTotes;
    private readonly Dictionary<string, ToteSpec> _totesById;
    private readonly IReadOnlyList<StockSpec> _activeStock;
    private readonly Dictionary<string, StockSpec> _stockById;
    private readonly Dictionary<string, HardwareSpec> _hardwareByCode;
    private readonly Dictionary<string, ToolSpec> _toolsById;

    /// <summary>A price guess with the two store links every board line carries (CR-25).</summary>
    public static Offer PricedOffer(int cents, string? name = null) =>
        new(cents, [new("home-depot", "https://hd.test/item"), new("lowes", "https://lowes.test/item")], name);

    /// <summary>An offer for each of <paramref name="lengths"/>, for a stock built with <c>Offers = PricedAt(...)</c>.</summary>
    public static IReadOnlyDictionary<decimal, Offer> PricedAt(params decimal[] lengths) =>
        lengths.ToDictionary(length => length, length => PricedOffer((int)length * 5, $"{length / 12m:0.##} ft board"));

    /// <summary>What the store asks for an 8, 10, 12 and 16 ft stud, as seeded: which lengths to buy depends on it (CR-05).</summary>
    public static IReadOnlyDictionary<decimal, Offer> StudsAt(params int[] cents) =>
        new[] { 96m, 120m, 144m, 192m }.Zip(cents).ToDictionary(x => x.First, x => PricedOffer(x.Second, $"{x.First / 12m:0} ft board"));

    /// <summary>The hardware the tote wall and the test plans list, priced (CR-25).</summary>
    public static readonly HardwareSpec[] DefaultHardware =
    [
        new("screw-3in", 100, PricedOffer(1198)), new("screw-2-5in", 100, PricedOffer(998)),
        new("wall-screw", 25, PricedOffer(2498)), new("SCR-158", null, PricedOffer(12)),
    ];

    public InMemoryReferenceDataProvider(
        IEnumerable<ToteSpec> activeTotes,
        IEnumerable<StockSpec> activeStock,
        IEnumerable<ToteSpec>? retiredTotes = null,
        IEnumerable<StockSpec>? retiredStock = null,
        IEnumerable<HardwareSpec>? hardware = null,
        IEnumerable<ToolSpec>? tools = null)
    {
        _hardwareByCode = (hardware ?? DefaultHardware).ToDictionary(h => h.Code, StringComparer.Ordinal);
        _toolsById = (tools ?? []).ToDictionary(t => t.Id, StringComparer.Ordinal);
        _activeTotes = [.. activeTotes];
        _activeStock = [.. activeStock];
        _totesById = _activeTotes.Concat(retiredTotes ?? []).ToDictionary(t => t.Id, StringComparer.Ordinal);
        _stockById = _activeStock.Concat(retiredStock ?? []).ToDictionary(s => s.Id, StringComparer.Ordinal);
    }

    /// <summary>The Greenmade 27 gal tote (CLAUDE.md §6) as seeded by ST-07.</summary>
    public static readonly ToteSpec Greenmade27 = new()
    {
        Id = "greenmade-27", DisplayName = "Greenmade 27 gal (Costco)", Brand = "Greenmade", Model = "27 gal",
        Store = "Costco", NominalGallons = 27, RimWidth = 20.25m, Depth = 30m, HeightWithLid = 14.5m,
        LipHeight = 12.875m, RimThickness = 1.25m, Verified = true,
        Offer = new(799, [new("costco", "https://costco.test/tote")]),
    };

    /// <summary>A second active tote, so tests can pick something other than the default.</summary>
    public static readonly ToteSpec Hdx27 = new()
    {
        Id = "hdx-27", DisplayName = "HDX 27 gal (Home Depot)", Brand = "HDX", Model = "27 gal",
        Store = "Home Depot", NominalGallons = 27, RimWidth = 20.5m, Depth = 29.75m, HeightWithLid = 15.25m,
        LipHeight = 13.25m, RimThickness = 1.25m, Verified = false,
        Offer = new(699, [new("home-depot", "https://hd.test/tote")]),
    };

    /// <summary>A retired tote: found by id, but not offered (PE-D12).</summary>
    public static readonly ToteSpec RetiredTote = new()
    {
        Id = "greenmade-27-old", DisplayName = "Greenmade 27 gal (first measurement)", Brand = "Greenmade",
        Model = "27 gal", Store = "Costco", NominalGallons = 27, RimWidth = 20m, Depth = 30m, HeightWithLid = 14.5m,
        LipHeight = 12.75m, RimThickness = 1.25m, Verified = false,
    };

    /// <summary>Shelf board used by <see cref="TestShelfPlan"/>.</summary>
    public static readonly StockSpec OneByTwelve = new()
    {
        Id = "1x12", DisplayName = "1x12 board", ActualThickness = 0.75m, ActualWidth = 11.25m,
        Treated = false, LengthsAvailable = [96m, 120m, 144m], Offers = PricedAt(96m, 120m, 144m),
    };

    public static readonly StockSpec TwoByFour = new()
    {
        Id = "2x4", DisplayName = "2x4 (kiln-dried stud)", ActualThickness = 1.5m, ActualWidth = 3.5m,
        Treated = false, LengthsAvailable = [96m, 120m, 144m, 192m], Offers = StudsAt(378, 542, 572, 758),
    };

    /// <summary>Two active totes, one retired; 1x12 and 2x4 stock.</summary>
    public static InMemoryReferenceDataProvider Default() =>
        new([Greenmade27, Hdx27], [OneByTwelve, TwoByFour], retiredTotes: [RetiredTote]);

    public IReadOnlyList<ToteSpec> ActiveTotes() => _activeTotes;

    public ToteSpec? ToteById(string id) => _totesById.GetValueOrDefault(id);

    public IReadOnlyList<StockSpec> ActiveStock() => _activeStock;

    public StockSpec? StockById(string id) => _stockById.GetValueOrDefault(id);

    public HardwareSpec? HardwareById(string code) => _hardwareByCode.GetValueOrDefault(code);
    public ToolSpec? ToolById(string id) => _toolsById.GetValueOrDefault(id);
}
