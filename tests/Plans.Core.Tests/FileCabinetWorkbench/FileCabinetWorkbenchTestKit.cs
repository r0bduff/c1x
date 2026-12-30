using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.FileCabinetWorkbench;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;

namespace Plans.Core.Tests.FileCabinetWorkbench;

/// <summary>The workbench tests' reference data (the stock rows as CR-37 seeds them), configure and golden cases.</summary>
public static class FileCabinetWorkbenchTestKit
{
    public static StockSpec Board(string id, decimal thickness, decimal width, params decimal[] lengths) => new()
    {
        Id = id, DisplayName = id, ActualThickness = thickness, ActualWidth = width, Treated = false,
        LengthsAvailable = lengths, Offers = InMemoryReferenceDataProvider.PricedAt(lengths),
    };

    public static StockSpec Sheet(string id, decimal thickness, decimal width = 48m, params decimal[] lengths) =>
        Board(id, thickness, width, lengths is [] ? [96m] : lengths) with { Kind = StockKind.Sheet };

    /// <summary>The plywood both paid plans use, sold as a full sheet or a 4x4 (CR-04).</summary>
    public static StockSpec CabinetPlywood => Sheet(FileCabinetWorkbenchV2.CabinetPlywood, 0.71875m, 48m, 48m, 96m);

    public static InMemoryReferenceDataProvider ReferenceData(
        StockSpec? foot = null, StockSpec? trim = null, StockSpec? plywood = null, StockSpec? mdf = null, StockSpec? laminate = null) =>
        new([InMemoryReferenceDataProvider.Greenmade27],
        [
            plywood ?? CabinetPlywood,
            mdf ?? Sheet(FileCabinetWorkbenchV2.MdfStock, 0.75m),
            laminate ?? Sheet(FileCabinetWorkbenchV2.LaminateStock, 0.0625m),
            InMemoryReferenceDataProvider.TwoByFour,
            foot ?? Board(FileCabinetWorkbenchV2.FootStock, 3.5m, 3.5m, 96m),
            trim ?? Board(FileCabinetWorkbenchV2.TrimStock, 0.75m, 1.5m, 96m),
        ], hardware: Hardware, tools: Tools);

    private static readonly ToolSpec[] Tools = [.. new FileCabinetWorkbenchV2().ToolIds.Select(ReadTool)];

    public static ToolSpec ReadTool(string id)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ToolCatalog", $"{id}.json")));
        var model = json.RootElement;
        var footprint = model.GetProperty("footprint");
        var points = new Dictionary<string, Vec3>();
        if (model.TryGetProperty("points", out var namedPoints))
            foreach (var point in namedPoints.EnumerateObject())
                points.Add(point.Name, new(point.Value[0].GetDecimal(), point.Value[1].GetDecimal(), point.Value[2].GetDecimal()));

        return new(id, model.GetProperty("version").GetInt32(), model.GetProperty("name").GetString()!,
            new(footprint.GetProperty("width").GetDecimal(), footprint.GetProperty("height").GetDecimal(),
                footprint.GetProperty("depth").GetDecimal()), points);
    }

    private static readonly HardwareSpec[] Hardware =
    [
        .. new[]
        {
            "wall-screw", "pocket-screw-1-1-4in", "wood-screw-1-1-4in", "wood-screw-1-5-8in", "wood-screw-2in",
            "brad-1-1-4in", "contact-cement", "wood-glue", "saw-bolt", "exterior-screw-3-1-2in",
        }.Select(code => new HardwareSpec(code, null, InMemoryReferenceDataProvider.PricedOffer(100))),
    ];

    public static ConfigureResult Configure(
        IReadOnlyDictionary<string, string> raw, IReferenceDataProvider? data = null, bool owned = true) =>
        new PlanEngine(new PlanCatalog([new FileCabinetWorkbenchV2()], released: [FileCabinetWorkbenchV2.Id]), data ?? ReferenceData())
            .Configure(FileCabinetWorkbenchV2.Id, version: null, new RawInputs { Values = raw }, owned);

    private static readonly JsonElement Golden = GoldenCases.Load("EP-File-Cabinet-Workbench");

    public static IEnumerable<string> CaseIds() =>
        Golden.GetProperty("cases").EnumerateArray().Select(c => c.GetProperty("id").GetString()!);

    public static JsonElement Case(string id) =>
        Golden.GetProperty("cases").EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);

    public static Dictionary<string, string> InputsOf(string id) =>
        Case(id).GetProperty("inputs").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);

    public static ConfigureResult Configured(string id) => Configure(InputsOf(id));
}
