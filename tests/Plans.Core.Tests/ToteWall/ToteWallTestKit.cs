using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.ToteWall;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;

namespace Plans.Core.Tests.ToteWall;

/// <summary>What the tote wall tests share: reference data, a way to configure, and the golden cases.</summary>
public static class ToteWallTestKit
{
    /// <summary>The pressure-treated 2x4 as seeded (ST-07): same size as the 2x4, same lengths.</summary>
    public static readonly StockSpec TwoByFourTreated = new()
    {
        Id = ToteWallV1.TreatedStock, DisplayName = "2x4 pressure-treated", ActualThickness = 1.5m,
        ActualWidth = 3.5m, Treated = true, LengthsAvailable = [96m, 120m, 144m, 192m],
        Offers = InMemoryReferenceDataProvider.PricedAt(96m, 120m, 144m, 192m),
    };

    /// <summary>The three unverified presets CR-11 seeds, with the sizes of its table (a database test checks the rows).</summary>
    public static readonly ToteSpec Hdx27 = Preset("hdx-27", "HDX", "Tough Tote 27 gal", "Home Depot", 19.625m, 28.5m, 15.25m, 13.625m, 998, "home-depot");

    public static readonly ToteSpec Commander27 = Preset("commander-27", "Project Source", "Commander 27 gal", "Lowe's", 20.625m, 30.625m, 14.5m, 12.875m, 998, "lowes");

    public static readonly ToteSpec MembersMark27 = Preset("members-mark-27", "Member's Mark", "27 gal", "Sam's Club", 20.625m, 30.625m, 14.5m, 12.875m, 798, "sams-club");

    private static ToteSpec Preset(string id, string brand, string model, string store, decimal rim, decimal depth, decimal height, decimal lip, int cents, string storeId) => new()
    {
        Id = id, DisplayName = $"{brand} {model} ({store})", Brand = brand, Model = model, Store = store, NominalGallons = 27,
        RimWidth = rim, Depth = depth, HeightWithLid = height, LipHeight = lip, RimThickness = 1.25m, Verified = false,
        Offer = new(cents, [new(storeId, $"https://{storeId}.test/tote")]),
    };

    /// <summary>The four catalog totes (Greenmade first, CR-11) plus both 2x4 stocks: all the tote wall needs from the database.</summary>
    public static InMemoryReferenceDataProvider ReferenceData(StockSpec? treated = null) =>
        new([InMemoryReferenceDataProvider.Greenmade27, Hdx27, Commander27, MembersMark27],
            [InMemoryReferenceDataProvider.TwoByFour, treated ?? TwoByFourTreated]);

    /// <summary>The engine with the real tote wall.</summary>
    public static PlanEngine Engine(IReferenceDataProvider? data = null) =>
        new(new PlanCatalog([new ToteWallV1()]), data ?? ReferenceData());

    public static ConfigureResult Configure(IReadOnlyDictionary<string, string> raw, IReferenceDataProvider? data = null) =>
        Engine(data).Configure(ToteWallV1.Id, version: null, new RawInputs { Values = raw });

    /// <summary>The clean inputs and the reference values the engine would hand the plan, for tests that call it directly.</summary>
    public static (NormalizedInputs Inputs, ReferenceValues Reference) Prepare(
        IReadOnlyDictionary<string, string> raw, IReferenceDataProvider? data = null)
    {
        data ??= ReferenceData();
        var plan = new ToteWallV1();
        var options = new CatalogOptions(new Dictionary<string, IEnumerable<string>>
        {
            [ReferenceCatalogs.Totes] = data.ActiveTotes().Select(t => t.Id),
        });
        var (inputs, _) = InputNormalizer.Normalize(plan.Schema, new RawInputs { Values = raw }, options);

        var totes = new List<KeyValuePair<string, ToteSpec>>();
        if (inputs.GetCatalogRef(ToteWallInputs.Keys.Tote) is var id && id != CatalogRefInput.Custom)
            totes.Add(KeyValuePair.Create(ToteWallInputs.Keys.Tote, data.ToteById(id)!));
        var stock = plan.StockIds.Select(s => KeyValuePair.Create(s, data.StockById(s)!));
        return (inputs, new ReferenceValues(totes, stock));
    }

    // ---- golden cases ----

    private static readonly JsonElement Golden = GoldenCases.Load("EP-Tote-Wall");

    /// <summary>Every golden case, TW-GC-01 to TW-GC-27 (18 and 19 are the rim overhang cases, ST-03; 20 and 21 the ceiling limit, CR-07; 22 to 24 the width limit, CR-08; 25 the shopping list, CR-25; 26 and 27 the ceiling fix, CR-26).</summary>
    public static IEnumerable<JsonElement> Cases() => Golden.GetProperty("cases").EnumerateArray();

    public static JsonElement Case(string id) =>
        Golden.GetProperty("cases").EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);

    public static int CaseCount => Golden.GetProperty("cases").GetArrayLength();

    public static IReadOnlyDictionary<string, string> InputsOf(JsonElement golden) =>
        golden.GetProperty("inputs").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);
}
