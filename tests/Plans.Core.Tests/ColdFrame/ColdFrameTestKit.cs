using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.ColdFrame;
using Plans.Core.Reference;
using Plans.Core.Tests.Engine;
using static Plans.Core.Tests.FileCabinetWorkbench.FileCabinetWorkbenchTestKit;

namespace Plans.Core.Tests.ColdFrame;

/// <summary>The cold frame tests' reference data (the stock rows as CR-37 seeds them), configure and golden cases.</summary>
public static class ColdFrameTestKit
{
    public static InMemoryReferenceDataProvider ReferenceData() =>
        new([InMemoryReferenceDataProvider.Greenmade27],
        [
            Board(ColdFrameV1.BoardStock, 0.75m, 5.5m, 96m),
            Board(ColdFrameV1.SquareStock, 1.5m, 1.5m, 96m),
            Board(ColdFrameV1.BeamStock, 1.5m, 3.5m, 96m),
            Board(ColdFrameV1.SlatStock, 0.75m, 1.5m, 96m),
            Sheet(ColdFrameV1.Panel6Stock, 0.5m, 26m, 72m) with { Glazing = true },
            Sheet(ColdFrameV1.Panel8Stock, 0.5m, 26m, 96m) with { Glazing = true },
        ], hardware: Hardware);

    /// <summary>The hardware the steps list, as seeded (boxed screws; the weatherstrip has links and no price).</summary>
    private static readonly HardwareSpec[] Hardware =
    [
        Item("exterior-screw", 100, 1198), Item("exterior-screw-3in", 50, 1298), Item("roofing-screw", 100, 1498),
        Item("strap-hinge", null, 648), Item("closure-strip", null, 398), Item("foam-weatherstrip", null, 0),
        Item("wood-glue", null, 598),
    ];

    private static HardwareSpec Item(string code, int? box, int cents) =>
        new(code, box, InMemoryReferenceDataProvider.PricedOffer(cents));

    public static ConfigureResult Configure(IReadOnlyDictionary<string, string> raw) =>
        new PlanEngine(new PlanCatalog([new ColdFrameV1()], released: [ColdFrameV1.Id]), ReferenceData())
            .Configure(ColdFrameV1.Id, version: null, new RawInputs { Values = raw }, owned: true);

    private static readonly JsonElement Golden = GoldenCases.Load("EP-Cold-Frame");

    public static IEnumerable<string> CaseIds() =>
        Golden.GetProperty("cases").EnumerateArray().Select(c => c.GetProperty("id").GetString()!);

    public static JsonElement Case(string id) =>
        Golden.GetProperty("cases").EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);

    public static JsonElement Expected(string id) => Case(id).GetProperty("expected");

    public static Dictionary<string, string> InputsOf(string id) =>
        Case(id).GetProperty("inputs").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);

    public static ConfigureResult Configured(string id) => Configure(InputsOf(id));

    /// <summary>CR-43 Req 3: each lid's two roof panel pieces lap by two ribs, and nest there (FR-D8).</summary>
    public static readonly (string, string)[] MeantToOverlap =
        [.. Enumerable.Range(1, 3).Select(lid => ($"lid-{lid}-panel-1", $"lid-{lid}-panel-2"))];
}
