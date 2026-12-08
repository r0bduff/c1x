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
    };

    /// <summary>Greenmade plus both 2x4 stocks: all the tote wall needs from the database.</summary>
    public static InMemoryReferenceDataProvider ReferenceData(StockSpec? treated = null) =>
        new([InMemoryReferenceDataProvider.Greenmade27],
            [InMemoryReferenceDataProvider.TwoByFour, treated ?? TwoByFourTreated]);

    /// <summary>The engine with the real tote wall, but a Generate that builds nothing (ST-02 builds the parts).</summary>
    public static PlanEngine Engine(IReferenceDataProvider? data = null) =>
        new(new PlanCatalog([new ValidationOnlyToteWall()]), data ?? ReferenceData());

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

    /// <summary>
    /// The cases ST-01 covers: every one that doesn't send <c>customRimOverhang</c>. TW-GC-18 and
    /// TW-GC-19 (added 2026-12-08) test the rim-overhang input and its error, which ST-03 builds.
    /// </summary>
    public static IEnumerable<JsonElement> Cases() =>
        Golden.GetProperty("cases").EnumerateArray().Where(c => !c.GetProperty("inputs").TryGetProperty("customRimOverhang", out _));

    public static JsonElement Case(string id) =>
        Golden.GetProperty("cases").EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);

    public static int CaseCount => Golden.GetProperty("cases").GetArrayLength();

    public static IReadOnlyDictionary<string, string> InputsOf(JsonElement golden) =>
        golden.GetProperty("inputs").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);

    /// <summary>The real tote wall, with a Generate that returns an empty result so a configure call can finish.</summary>
    private sealed class ValidationOnlyToteWall : IPlanGenerator
    {
        private readonly ToteWallV1 _inner = new();

        public PlanIdentity Identity => _inner.Identity;
        public InputSchema Schema => _inner.Schema;
        public IReadOnlyList<string> StockIds => _inner.StockIds;
        public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) =>
            _inner.Validate(inputs, reference);
        public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => new();
    }
}
