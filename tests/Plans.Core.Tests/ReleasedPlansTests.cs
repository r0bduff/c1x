using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.ColdFrame;
using Plans.Core.Plans.FileCabinetWorkbench;
using Plans.Core.Plans.PowerWall;
using Plans.Core.Plans.ToteWall;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Shopping;
using Plans.Core.Tests.ColdFrame;
using Plans.Core.Tests.FileCabinetWorkbench;
using Plans.Core.Tests.PowerWall;
using Plans.Core.Tests.ToteWall;

namespace Plans.Core.Tests;

/// <summary>
/// EP-Plan-Engine/CR-42: a released plan version never changes what it tells someone to cut, buy or do (PE-D38).
/// Recordings/released-plans.json holds a hash for every golden case of every released version, first made from
/// v0.6.0. A new version or case adds an entry; an existing entry is never edited or removed. A change to a released
/// plan ships as a new version. Words, prices, links, looks and camera views are not held and can be corrected in place.
/// </summary>
public class ReleasedPlansTests
{
    private sealed record Released(IPlanGenerator Plan, Func<IReferenceDataProvider> Data, string Epic);

    private static readonly Released[] Plans =
    [
        new(new ToteWallV1(), () => ToteWallTestKit.ReferenceData(), "EP-Tote-Wall"),
        new(new ToteWallV2(), () => ToteWallTestKit.ReferenceData(), "EP-Tote-Wall"),
        new(new FileCabinetWorkbenchV1(), () => FileCabinetWorkbenchTestKit.ReferenceData(), "EP-File-Cabinet-Workbench"),
        new(new FileCabinetWorkbenchV2(), () => FileCabinetWorkbenchTestKit.ReferenceData(), "EP-File-Cabinet-Workbench"),
        new(new PowerWallV1(), () => PowerWallTests.ReferenceData(), "EP-Power-Wall"),
        new(new PowerWallV2(), () => PowerWallTests.ReferenceData(), "EP-Power-Wall"),
        new(new ColdFrameV1(), () => ColdFrameTestKit.ReferenceData(), "EP-Cold-Frame"),
    ];

    private static readonly Dictionary<string, Dictionary<string, string>> Recordings =
        JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Recordings", "released-plans.json")))!;

    public static TheoryData<string, string> GoldenCaseIds()
    {
        var data = new TheoryData<string, string>();
        foreach (var released in Plans)
            foreach (var golden in GoldenCases.Load(released.Epic).GetProperty("cases").EnumerateArray())
                data.Add(released.Plan.Identity.ToString(), golden.GetProperty("id").GetString()!);
        return data;
    }

    [Theory]
    [MemberData(nameof(GoldenCaseIds))]
    public void CR42_AC1_EveryGoldenCaseOfAReleasedPlanMatchesItsRecording(string version, string caseId) =>
        Assert.Null(Problem(Recordings, version, caseId, Configured(version, caseId)));

    [Fact]
    public void CR02_AC4_EveryPowerWallGoldenCaseStillMatchesItsRecording() =>
        Assert.All(GoldenCases.Load("EP-Power-Wall").GetProperty("cases").EnumerateArray().Select(c => c.GetProperty("id").GetString()!),
            caseId => Assert.Null(Problem(Recordings, "drill-battery-wall@1", caseId, Configured("drill-battery-wall@1", caseId))));

    [Fact]
    public void CR42_AC2_APartASixteenthLongerFailsNamingThePlanAndCase()
    {
        var configured = Configured("cold-frame@1", "FR-GC-01");
        var result = configured.Result!;
        var changed = result with { Parts = [result.Parts[0] with { Length = result.Parts[0].Length + 0.0625m }, .. result.Parts.Skip(1)] };

        var problem = Problem(Recordings, "cold-frame@1", "FR-GC-01", With(configured, changed));

        Assert.Contains("cold-frame@1 FR-GC-01", problem, StringComparison.Ordinal);
        Assert.Contains("ships as a new version", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void CR42_AC3_AScrewCountAStepsPartOrASummaryNumberFails()
    {
        var configured = Configured("tote-wall@1", "TW-GC-01");
        var result = configured.Result!;
        var step = result.Steps.First(s => s.PartNumbers.Count > 0);
        var number = result.Summary.OfType<SingleSummaryValue>().First();

        PlanResult[] changes =
        [
            result with { Hardware = [result.Hardware[0] with { Quantity = result.Hardware[0].Quantity + 1 }, .. result.Hardware.Skip(1)] },
            result with { Steps = [.. result.Steps.Select(s => s == step ? s with { PartNumbers = [.. s.PartNumbers.Skip(1)] } : s)] },
            result with { Summary = [.. result.Summary.Select(v => v == number
                ? new SingleSummaryValue(number.Key, number.Label, number.IsHeadline, number.Value + 1, number.Unit)
                : v)] },
        ];

        Assert.All(changes, changed => Assert.NotNull(Problem(Recordings, "tote-wall@1", "TW-GC-01", With(configured, changed))));
    }

    [Fact]
    public void CR42_AC4_ACaptionALabelOrAPriceCanChange()
    {
        var configured = Configured("tote-wall@1", "TW-GC-01");
        var result = configured.Result!;
        var number = result.Summary.OfType<SingleSummaryValue>().First();
        var reworded = With(configured, result with
        {
            Steps = [result.Steps[0] with { Caption = "Reworded." }, .. result.Steps.Skip(1)],
            Summary = [.. result.Summary.Select(v => v == number
                ? new SingleSummaryValue(number.Key, "Relabelled", number.IsHeadline, number.Value, number.Unit)
                : v)],
        });
        var lines = configured.Shopping!.Groups[0];
        var repriced = reworded with
        {
            Shopping = new ShoppingList([lines with { Lines = [.. lines.Lines.Select(l => l with { PriceEach = l.PriceEach + 100 })] }]),
        };

        Assert.Null(Problem(Recordings, "tote-wall@1", "TW-GC-01", repriced));
    }

    [Fact]
    public void CR42_AC5_AGoldenCaseWithNoRecordingFailsNamingIt()
    {
        var problem = Problem([], "cold-frame@1", "FR-GC-01", Configured("cold-frame@1", "FR-GC-01"));

        Assert.Contains("cold-frame@1 FR-GC-01 has no recording", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void CR42_AC5_EveryReleasedPlanInCoreIsChecked()
    {
        var inCore = typeof(IPlanGenerator).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(IPlanGenerator).IsAssignableFrom(t))
            .Select(t => ((IPlanGenerator)Activator.CreateInstance(t)!).Identity)
            .Where(identity => identity.IsReleased)
            .Select(identity => identity.ToString());

        Assert.Equal(inCore.Order(StringComparer.Ordinal),
            Plans.Select(p => p.Plan.Identity.ToString()).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void CR42_Req6_EveryRecordingStillHasItsGoldenCase()
    {
        var recorded = Recordings.SelectMany(version => version.Value.Keys.Select(caseId => $"{version.Key} {caseId}"));
        var golden = Plans.SelectMany(released => GoldenCases.Load(released.Epic).GetProperty("cases").EnumerateArray()
            .Select(c => $"{released.Plan.Identity} {c.GetProperty("id").GetString()}"));

        Assert.Empty(recorded.Except(golden));
    }

    internal static ConfigureResult Configured(string version, string caseId)
    {
        var (plan, data, epic) = Plans.Single(p => p.Plan.Identity.ToString() == version);
        var inputs = GoldenCases.Load(epic).GetProperty("cases").EnumerateArray()
            .Single(c => c.GetProperty("id").GetString() == caseId)
            .GetProperty("inputs").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);
        var id = plan.Identity.Id;
        return new PlanEngine(new PlanCatalog([plan], released: [id]), data())
            .Configure(id, plan.Identity.Version, new RawInputs { Values = inputs }, owned: true);
    }

    private static ConfigureResult With(ConfigureResult from, PlanResult result) =>
        ConfigureResult.Ok(from.Plan!, from.Inputs, from.Notices, from.Checks, from.Reference!, result) with { Shopping = from.Shopping };

    /// <summary>Why this case fails the check, or null when it matches its recording.</summary>
    private static string? Problem(
        Dictionary<string, Dictionary<string, string>> recordings, string version, string caseId, ConfigureResult configured)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Held(configured))));
        if (!recordings.GetValueOrDefault(version, []).TryGetValue(caseId, out var recorded))
            return $"{version} {caseId} has no recording. For a new version or case, add \"{caseId}\": \"{hash}\" under \"{version}\".";

        return hash == recorded
            ? null
            : $"{version} {caseId} no longer matches its recording. A change to a released plan ships as a new version; "
                + "never edit the recording.";
    }

    /// <summary>What a released version holds fixed (CR-42 Req 1), one line per thing, in an order of its own.</summary>
    private static string Held(ConfigureResult configured)
    {
        var lines = new List<string> { $"outcome {configured.Outcome}" };
        lines.AddRange(configured.Validation.Select(v => $"check {v.Code} {v.Severity}").Order(StringComparer.Ordinal));
        if (configured.Result is not { } result)
            return string.Join('\n', lines);

        lines.AddRange(result.Parts.OrderBy(p => p.Id, StringComparer.Ordinal).Select(p =>
            $"part {p.Id} {p.PartNumber} {p.Letter} {p.Role} {p.Stock} {N(p.Length)} {N(p.Width)} {N(p.Thickness)}"
            + (p.SheetBlank is { } blank ? $" blank {blank.Id} {N(blank.Width)} {N(blank.Length)}" : "")
            + $" at {N(p.Min.X)} {N(p.Min.Y)} {N(p.Min.Z)} facing {p.Orientation.X} {p.Orientation.Y} {p.Orientation.Z}"
            + (p.Rotation is { } turn ? $" turn {turn.About} {N(turn.Run)} {N(turn.Rise)}" : "")
            + $" cuts {string.Join(';', p.Cuts.Select(Text))} step {p.Step}"));
        lines.AddRange(result.Hardware.Select(h => $"hardware {h.Code} {h.Quantity} {h.Unit}").Order(StringComparer.Ordinal));
        lines.AddRange(result.Steps.OrderBy(s => s.Number).Select(s =>
            $"step {s.Number} parts {Sorted(s.PartNumbers)} works on {Sorted(s.WorksOn)} uses {Sorted(s.HardwareCodes)} "
            + Sorted(s.HardwareCounts.Select(c => $"{c.Key}={c.Value}"))));
        lines.AddRange(result.Summary.OrderBy(v => v.Key, StringComparer.Ordinal).Select(v => v switch
        {
            SingleSummaryValue single => $"summary {v.Key} {N(single.Value)} {single.Unit}",
            TableSummaryValue table => $"summary {v.Key} " + string.Join('|', table.Rows.Select(row =>
                string.Join(',', row.OfType<NumberCell>().Select(cell => $"{N(cell.Value)} {cell.Unit}")))),
            _ => throw new InvalidOperationException($"Unknown summary value '{v.Key}'."),
        }));
        return string.Join('\n', lines);
    }

    // Field by field: Clip.Pitch is only wording for the angle, and record ToString would hold it.
    private static string Text(Cut cut) => cut switch
    {
        Hole h => $"hole {N(h.U)} {N(h.V)} {N(h.Diameter)}",
        Slot s => $"slot {s.Edge} {N(s.Center)} {N(s.Width)} {N(s.Length)}",
        Clip c => $"clip {c.Corner} {N(c.DU)} {N(c.DV)}",
        Bevel b => $"bevel {b.Edge} {N(b.Slope.Rise)} {N(b.Slope.Run)} {b.LongFace}",
        _ => throw new InvalidOperationException($"Unknown cut {cut.GetType().Name}."),
    };

    private static string Sorted(IEnumerable<string> values) => string.Join(',', values.Order(StringComparer.Ordinal));

    // Far finer than 1/16", and the same whatever a decimal's scale (1.5 and 1.50) or the machine's trigonometry.
    private static string N(decimal value) => Math.Round(value, 6).ToString("0.######", CultureInfo.InvariantCulture);
}
