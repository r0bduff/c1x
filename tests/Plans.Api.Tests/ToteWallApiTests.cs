using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.ToteWall;
using Plans.Core.Units;

namespace Plans.Api.Tests;

/// <summary>
/// EP-Tote-Wall/ST-01 through the real API: the plan is registered by <c>AddPlans()</c> (these tests
/// keep that registration instead of swapping in test plans) and served by the engine's endpoints.
/// </summary>
public class ToteWallApiTests
{
    private static ApiFactory App() => new()
    {
        Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
    };

    [Fact]
    public async Task CR32_AC9_TheFloorStandingToteWallHasNoWallHungNoticeOrAnchorSteps()
    {
        using var app = App();
        var client = app.CreateClient();
        var detail = await client.GetJson("/api/v1/plans/tote-wall");
        Assert.False(detail.GetProperty("wallHung").GetBoolean());
        Assert.False(detail.TryGetProperty("wallHungNotice", out _));

        var inputs = JsonSerializer.Serialize(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-13")));
        var result = await client.PostJson("/api/v1/plans/tote-wall/configure", $$"""{ "inputs": {{inputs}} }""");
        Assert.Equal("ok", result.Str("outcome"));
        var steps = result.Items("steps");
        Assert.NotEmpty(steps);
        Assert.All(steps, step => Assert.False(step.GetProperty("anchor").GetBoolean()));
    }

    [Fact]
    public async Task CR27_AC1_ToteWallDetailSuppliesItsOwnContent()
    {
        using var app = App();
        var detail = await app.CreateClient().GetJson("/api/v1/plans/tote-wall");

        Assert.Equal("tote wall", detail.Str("shortName"));
        var tools = detail.Items("tools");
        Assert.NotEmpty(tools);
        Assert.All(tools, tool =>
        {
            Assert.False(string.IsNullOrWhiteSpace(tool.Str("use")));
            Assert.Contains(tool.Str("needed"), new[] { "required", "helpful" });
        });
        Assert.Contains(tools, tool => tool.TryGetProperty("cheaper", out var cheaper) && !string.IsNullOrWhiteSpace(cheaper.GetString()));
        Assert.NotEmpty(detail.Items("finishing"));
        Assert.InRange(detail.Items("questions").Length, 1, 8);
    }

    [Theory]
    [InlineData("TW-GC-01", false)]
    [InlineData("TW-GC-13", true)]
    [InlineData("TW-GC-17", false)]
    public async Task CR27_AC2_AssemblyCoversEachPartLetterOnceAndPeopleMatchesMounting(string caseId, bool wall)
    {
        using var app = App();
        var inputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case(caseId));
        var result = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure",
            JsonSerializer.Serialize(new { inputs }));

        var people = Assert.Single(result.Items("glance"), fact => fact.Str("key") == "people");
        Assert.Equal("2 to stand it up", people.Str("value"));
        Assert.Equal(wall, people.Str("note").Contains("screw the rack to the wall", StringComparison.Ordinal));

        var partLetters = result.Items("parts").Where(part => part.TryGetProperty("letter", out _))
            .Select(part => part.Str("letter")).Distinct().Order().ToList();
        Assert.NotEmpty(partLetters);
        var notes = result.Items("assembly");
        Assert.All(notes, note => Assert.False(string.IsNullOrWhiteSpace(note.Str("text"))));
        Assert.Equal(partLetters, notes.SelectMany(note => note.Items("letters")).Select(letter => letter.GetString()!).Order());

        var marked = Assert.Single(result.Items("summary"), item => item.TryGetProperty("showInHolds", out var mark) && mark.GetBoolean());
        Assert.Equal("toteCount", marked.Str("key"));
    }

    [Fact]
    public async Task CR27_AC3_APlanWithoutContentOmitsTheFields()
    {
        using var app = new ApiFactory();
        var client = app.CreateClient();
        var detail = await client.GetJson("/api/v1/plans/test-shelf");
        foreach (var name in new[] { "shortName", "tools", "finishing", "questions" })
            Assert.False(detail.TryGetProperty(name, out _), name);

        var result = await client.PostJson("/api/v1/plans/test-shelf/configure", "{}");
        Assert.Equal("ok", result.Str("outcome"));
        foreach (var name in new[] { "glance", "assembly" })
            Assert.False(result.TryGetProperty(name, out _), name);
        Assert.All(result.Items("summary"), item => Assert.False(item.TryGetProperty("showInHolds", out _)));
    }

    [Fact]
    public async Task ST01_AC1_ThePlanListShowsToteWallAsALiveFreeStoragePlan()
    {
        using var app = App();
        var plans = await app.CreateClient().GetJson("/api/v1/plans");

        var plan = plans.EnumerateArray().First();   // CR-17: it sorts first by position
        Assert.Equal("tote-wall", plan.Str("id"));
        Assert.Equal((2, 2), (plan.GetProperty("version").GetInt32(), plan.GetProperty("picturesFrom").GetInt32()));
        Assert.Equal("Tote storage wall", plan.Str("name"));
        Assert.Equal("live", plan.Str("status"));
        Assert.Equal("free", plan.Str("access"));
        Assert.Equal("Storage", plan.Str("category"));
    }

    [Fact]
    public async Task ST01_AC2_TheDescriptionHasEveryInputAndTheVerifiedGreenmade()
    {
        using var app = App();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/tote-wall");

        var inputs = plan.Items("inputs");
        Assert.Equal(
            ["bays", "rows", "gap", "tote", "customRimWidth", "customDepth", "customHeight", "customLipHeight",
                "customRimOverhang", "ripRails", "treatedBottom", "mounting", "ceilingHeight", "maxWidth"],
            inputs.Select(i => i.Str("key")));
        Assert.Equal(["number", "number", "number", "catalog-ref", "number", "number", "number", "number",
                "number", "bool", "bool", "choice", "number", "number"],
            inputs.Select(i => i.Str("type")));

        var gap = inputs[2];
        Assert.Equal((0.5m, 4m, 0.25m, 1.5m), (gap.GetProperty("min").GetDecimal(), gap.GetProperty("max").GetDecimal(),
            gap.GetProperty("step").GetDecimal(), gap.GetProperty("default").GetDecimal()));

        var customDepth = inputs[5].GetProperty("visibleWhen");
        Assert.Equal(("tote", "custom"), (customDepth.Str("key"), customDepth.Str("value")));

        // ST-03.AC1: the rim overhang, shown only for a custom tote.
        var overhang = inputs[8];
        Assert.Equal(("Tote", "Rim overhang", 0.5m, 2m, 0.0625m, 1.25m),
            (overhang.Str("group"), overhang.Str("label"), overhang.GetProperty("min").GetDecimal(),
                overhang.GetProperty("max").GetDecimal(), overhang.GetProperty("step").GetDecimal(),
                overhang.GetProperty("default").GetDecimal()));
        Assert.Equal("How far the lip sticks out past the side of the tote, measured just below the lip.", overhang.Str("help"));
        var overhangWhen = overhang.GetProperty("visibleWhen");
        Assert.Equal(("tote", "custom"), (overhangWhen.Str("key"), overhangWhen.Str("value")));

        var mounting = inputs[11];
        Assert.Equal("freestanding", mounting.Str("default"));
        Assert.Equal([("freestanding", "Free-standing, braced"), ("wall", "Screwed to the wall")],
            mounting.Items("options").Select(o => (o.Str("value"), o.Str("label"))));

        var ceiling = inputs[12];
        Assert.True(ceiling.GetProperty("optional").GetBoolean());
        Assert.Equal(JsonValueKind.Null, ceiling.GetProperty("default").ValueKind);

        var tote = plan.GetProperty("catalogs").Items("totes")[0];
        Assert.Equal("greenmade-27", tote.Str("id"));
        Assert.True(tote.GetProperty("verified").GetBoolean());
        Assert.Equal(20.25m, tote.GetProperty("rimWidth").GetDecimal());
    }

    [Fact]
    public async Task CR07_AC4_ConfiguringTheDefaultUnderA72InchCeilingBuildsWithTheCeilingWarning()
    {
        // TW-GC-04 (the default 4 x 5 under a 72" ceiling), read from golden-cases.json, never copied.
        var golden = ToteWallTestKit.Case("TW-GC-04");
        var expected = golden.GetProperty("expected");
        using var app = App();

        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure",
            JsonSerializer.Serialize(new { inputs = ToteWallTestKit.InputsOf(golden) }));

        Assert.Equal(expected.Str("outcome"), response.Str("outcome"));
        Assert.Equal(
            expected.Items("validation").Select(m => (m.Str("severity"), m.Str("code"), m.Str("inputKey"))),
            response.Items("validation").Select(m => (m.Str("severity"), m.Str("code"), m.Str("inputKey"))));
        Assert.Contains(response.Items("validation"), m => m.Str("code") == "CEILING_EXCEEDED");
    }

    // CR-12: TW-GC-01 through the real tote-wall plan, read from golden-cases.json, never copied.
    private static async Task<(JsonElement Expected, JsonElement Response)> ConfigureDefault()
    {
        var golden = ToteWallTestKit.Case("TW-GC-01");
        using var app = App();
        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure",
            JsonSerializer.Serialize(new { inputs = ToteWallTestKit.InputsOf(golden) }));
        return (golden.GetProperty("expected"), response);
    }

    [Fact]
    public async Task CR12_AC1_TheDefaultToteWallExtentIsTheGoldenCasesOverallSizeFromTheOrigin()
    {
        var (expected, response) = await ConfigureDefault();

        // Every number is within 1/16" (CR-11.AC1): the turned brace's outline leaves min a hair under 0.
        const decimal sixteenth = 0.0625m;
        void Near(decimal expectedValue, JsonElement vec, string axis) =>
            Assert.InRange(Math.Abs(vec.GetProperty(axis).GetDecimal() - expectedValue), 0, sixteenth);
        var extent = response.GetProperty("extent");
        foreach (var axis in new[] { "x", "y", "z" })
            Near(0, extent.GetProperty("min"), axis);
        var size = extent.GetProperty("size");
        Near(expected.GetProperty("overallWidth").GetDecimal(), size, "x");
        Near(expected.GetProperty("overallHeight").GetDecimal(), size, "y");
        Near(expected.GetProperty("overallDepth").GetDecimal(), size, "z");
    }

    [Fact]
    public async Task CR12_AC2_TheDefaultToteWallExtentTextsEqualTheSummarysOverallSizeTexts()
    {
        var (_, response) = await ConfigureDefault();

        var extent = response.GetProperty("extent");
        string SummaryText(string key) => response.Items("summary").Single(v => v.Str("key") == key).Str("text");
        Assert.Equal(SummaryText("overallWidth"), extent.Str("widthText"));
        Assert.Equal(SummaryText("overallHeight"), extent.Str("heightText"));
        Assert.Equal(SummaryText("overallDepth"), extent.Str("depthText"));
    }

    [Fact]
    public async Task CR13_AC5_TheDefaultToteWallsBoardsReadInFeet_EveryOtherLengthStaysInInches()
    {
        var (expected, response) = await ConfigureDefault();
        JsonElement Summary(string key) => response.Items("summary").Single(v => v.Str("key") == key);

        var boards = Summary("boardLength");
        Assert.Equal("ft", boards.Str("unit"));
        Assert.Equal("8'", boards.Str("text"));

        // Overall sizes and the extent stay in inches (PE-D33): 91 1/2", 84 1/2", 31 1/2".
        var extent = response.GetProperty("extent");
        foreach (var (key, extentText) in new[] { ("overallWidth", "widthText"), ("overallHeight", "heightText"), ("overallDepth", "depthText") })
        {
            var inches = InchFormatter.Format(expected.GetProperty(key).GetDecimal());
            Assert.Equal("in", Summary(key).Str("unit"));
            Assert.Equal(inches, Summary(key).Str("text"));
            Assert.Equal(inches, extent.Str(extentText));
        }
        Assert.Equal(["91 1/2\"", "84 1/2\"", "31 1/2\""], new[] { "widthText", "heightText", "depthText" }.Select(p => extent.Str(p)));

        // Every rail height and every part length is still written in inches (Cut style).
        var railCells = Summary("railHeights").Items("rows").SelectMany(row => row.EnumerateArray())
            .Where(cell => cell.Str("kind") == "number" && cell.Str("unit") != "count").ToList();
        Assert.NotEmpty(railCells);
        Assert.All(railCells, cell =>
        {
            Assert.Equal("in", cell.Str("unit"));
            Assert.Equal(InchFormatter.Format(cell.GetProperty("value").GetDecimal()), cell.Str("text"));
        });
        Assert.All(response.Items("parts"), part =>
            Assert.Equal(InchFormatter.Format(part.GetProperty("length").GetDecimal()), part.Str("lengthText")));
    }

    [Fact]
    public async Task ST05_AC1_TheShowcaseListsTheFourBuildsInOrder_EachWithItsGoldenCasesInputs()
    {
        using var app = App();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/tote-wall");

        (string Name, string CaseId)[] expected =
            [("Default", "TW-GC-01"), ("Three by four", "TW-GC-03"), ("Five wide", "TW-GC-17"), ("On the wall", "TW-GC-13")];
        var showcase = plan.Items("showcase");
        Assert.Equal(expected.Select(e => e.Name), showcase.Select(p => p.Str("name")));
        foreach (var (preset, (_, caseId)) in showcase.Zip(expected))
        {
            var inputs = preset.GetProperty("inputs").EnumerateObject().ToDictionary(i => i.Name, i => i.Value.GetString()!);
            Assert.Equal(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(caseId)).OrderBy(p => p.Key), inputs.OrderBy(p => p.Key));
        }
    }

    [Fact]
    public async Task CR26_AC1_TheCommonSizesAreClosetDefaultGarageBasementWithTheirInputsAndLabels()
    {
        using var app = App();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/tote-wall");

        var sizes = plan.Items("commonSizes");
        Assert.Equal(
            [("Closet", "3 x 4, 12 totes", "3", "4"), ("Default", "4 x 5, 20 totes", "4", "5"),
                ("Garage", "5 x 4, 20 totes", "5", "4"), ("Basement", "5 x 5, 25 totes", "5", "5")],
            sizes.Select(s => (s.Str("name"), s.Str("label"), s.GetProperty("inputs").Str("bays"), s.GetProperty("inputs").Str("rows"))));
    }

    [Fact]
    public async Task CR26_AC3_AConfiguredCeilingWarningCarriesItsFix_AndOtherChecksCarryNone()
    {
        using var app = App();
        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure",
            JsonSerializer.Serialize(new { inputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-26")) }));

        var checks = response.Items("checks");
        var fix = checks.Single(c => c.Str("code") == "CEILING_EXCEEDED").GetProperty("fix");
        Assert.Equal(("Drop a row", "4"), (fix.Str("label"), fix.GetProperty("inputs").Str("rows")));
        Assert.All(checks.Where(c => c.Str("code") != "CEILING_EXCEEDED"), c => Assert.Equal(JsonValueKind.Null, c.GetProperty("fix").ValueKind));
    }
}
