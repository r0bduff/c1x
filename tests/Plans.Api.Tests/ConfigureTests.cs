using System.Net;
using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.Engine;

namespace Plans.Api.Tests;

/// <summary>ST-08 Req 3: <c>POST /api/v1/plans/{id}/configure</c>.</summary>
public class ConfigureTests
{
    private const string Url = "/api/v1/plans/test-shelf/configure";

    private static async Task<JsonElement> Configure(string body, string url = Url)
    {
        using var app = new ApiFactory { Plans = [new TestShelfPlan(), new FormPlan()], ShowUnreleased = true };
        return await app.CreateClient().PostJson(url, body);
    }

    [Fact]
    public async Task CR22_Req8_ALetterIsSentWhenThePlanDeclaresOneAndAbsentOtherwise()
    {
        const string body = """{ "inputs": { "width": "30" } }""";
        var plain = await Configure(body);
        Assert.All(plain.Items("parts"), p => Assert.False(p.TryGetProperty("letter", out _)));

        using var app = new ApiFactory
        {
            Plans = [new TestShelfPlan { PartLetters = new Dictionary<string, string> { ["S-01"] = "A", ["H-01"] = "C" } }],
        };
        var lettered = (await app.CreateClient().PostJson(Url, body)).Items("parts");

        Assert.Equal("A", lettered[0].Str("letter"));        // S-01
        Assert.False(lettered[1].TryGetProperty("letter", out _));   // S-02 was not declared
        Assert.Equal("C", lettered[2].Str("letter"));        // H-01
    }

    [Fact]
    public async Task ST08_AC3_AValidBodyReturnsOkWithTheFullModel()
    {
        var result = await Configure("""{ "version": 1, "inputs": { "width": "30" } }""");

        Assert.Equal("ok", result.Str("outcome"));
        Assert.Equal("test-shelf", result.GetProperty("plan").Str("id"));
        Assert.Equal(1, result.GetProperty("plan").GetProperty("version").GetInt32());

        // test-shelf, defaults: 3 shelves of 1x12 (3/4" × 11 1/4"), greenmade-27 (14 1/2" tall),
        // so sides 3 × (14.5 + 1) = 46.5" tall.
        var parts = result.Items("parts");
        Assert.Equal(["side-left", "side-right", "shelf-1", "shelf-2", "shelf-3"], parts.Select(p => p.Str("id")));

        var side = parts[0];
        Assert.Equal("S-01", side.Str("partNumber"));
        Assert.Equal("Side", side.Str("name"));
        Assert.Equal("cut", side.Str("role"));
        Assert.Equal("1x12", side.Str("stock"));
        Assert.Equal(46.5m, side.GetProperty("length").GetDecimal());
        Assert.Equal(11.25m, side.GetProperty("width").GetDecimal());
        Assert.Equal(0.75m, side.GetProperty("thickness").GetDecimal());
        AssertVec(side.GetProperty("min"), 0, 0, 0);
        var orientation = side.GetProperty("orientation");
        Assert.Equal(("thickness", "length", "width"), (orientation.Str("x"), orientation.Str("y"), orientation.Str("z")));
        Assert.Equal(JsonValueKind.Null, side.GetProperty("rotation").ValueKind);
        Assert.Equal("lumber", side.Str("appearance"));
        Assert.Equal("grow", side.Str("assemble"));
        Assert.Equal(1, side.GetProperty("step").GetInt32());
        Assert.Equal(JsonValueKind.Null, side.GetProperty("group").ValueKind);
        Assert.Equal(JsonValueKind.Null, side.GetProperty("containerHints").ValueKind);

        // Computed: world size, face axes and display text.
        AssertVec(side.GetProperty("size"), 0.75m, 46.5m, 11.25m);
        Assert.Equal(("y", "z"), (side.GetProperty("faceAxes").Str("u"), side.GetProperty("faceAxes").Str("v")));
        Assert.Equal("46 1/2\"", side.Str("lengthText"));
        Assert.Equal("11 1/4\"", side.Str("widthText"));
        Assert.Equal("3/4\"", side.Str("thicknessText"));

        // The cord hole, as a cut with its kind.
        var hole = Assert.Single(side.Items("cuts"));
        Assert.Equal("hole", hole.Str("kind"));
        Assert.Equal(2m, hole.GetProperty("u").GetDecimal());
        Assert.Equal(5.625m, hole.GetProperty("v").GetDecimal());
        Assert.Equal(1m, hole.GetProperty("diameter").GetDecimal());
        Assert.Empty(parts[1].Items("cuts"));

        var hardware = Assert.Single(result.Items("hardware"));
        Assert.Equal(("SCR-158", 12, "each"), (hardware.Str("code"), hardware.GetProperty("quantity").GetInt32(), hardware.Str("unit")));

        var steps = result.Items("steps");
        Assert.Equal([1, 2], steps.Select(s => s.GetProperty("number").GetInt32()));
        Assert.Equal(["H-01"], steps[1].Items("partNumbers").Select(p => p.GetString()));
        Assert.Equal(["SCR-158"], steps[1].Items("hardwareCodes").Select(p => p.GetString()));

        // Summary values carry their display text.
        var summary = result.Items("summary");
        var width = summary[0];
        Assert.Equal(("single", "width", "Wide"), (width.Str("kind"), width.Str("key"), width.Str("label")));
        Assert.True(width.GetProperty("isHeadline").GetBoolean());
        Assert.Equal(30m, width.GetProperty("value").GetDecimal());
        Assert.Equal("in", width.Str("unit"));
        Assert.Equal("30\"", width.Str("text"));

        var table = summary[1];
        Assert.Equal("table", table.Str("kind"));
        Assert.Equal(["Shelf", "Top"], table.Items("columns").Select(c => c.GetString()));
        var firstRow = table.GetProperty("rows")[0];
        Assert.Equal(("text", "Shelf 1"), (firstRow[0].Str("kind"), firstRow[0].Str("text")));
        Assert.Equal(("number", 0.75m, "in", "3/4\""),
            (firstRow[1].Str("kind"), firstRow[1].GetProperty("value").GetDecimal(), firstRow[1].Str("unit"), firstRow[1].Str("text")));

        Assert.Empty(result.Items("notices"));
        Assert.Empty(result.Items("validation"));
    }

    [Fact]
    public async Task CR11_AC2_TheResponseCarriesTheOverallExtentWithItsText()
    {
        // test-shelf, defaults: 30" wide, sides 46 1/2" tall, 11 1/4" deep, nothing turned.
        var result = await Configure("""{ "inputs": { "width": "30" } }""");

        var extent = result.GetProperty("extent");
        AssertVec(extent.GetProperty("min"), 0, 0, 0);
        AssertVec(extent.GetProperty("size"), 30m, 46.5m, 11.25m);
        Assert.Equal("30\"", extent.Str("widthText"));
        Assert.Equal("46 1/2\"", extent.Str("heightText"));
        Assert.Equal("11 1/4\"", extent.Str("depthText"));
    }

    [Fact]
    public async Task CR11_AC4_AnInvalidResultHasNoExtent()
    {
        var result = await Configure("""{ "inputs": { "width": "45" } }""");

        Assert.Equal("invalid", result.Str("outcome"));
        Assert.Equal(JsonValueKind.Null, result.GetProperty("extent").ValueKind);
    }

    [Fact]
    public async Task ST08_Req3_ReturnsTheCanonicalInputsAndTheReferenceSnapshot()
    {
        var result = await Configure("""{ "inputs": { "tote": "hdx-27" } }""");

        var inputs = result.GetProperty("inputs");
        Assert.Equal("30", inputs.Str("width"));
        Assert.Equal("3", inputs.Str("shelves"));
        Assert.Equal("natural", inputs.Str("finish"));
        Assert.Equal("hdx-27", inputs.Str("tote"));

        var reference = result.GetProperty("reference");
        var tote = reference.GetProperty("totes").GetProperty("tote");
        Assert.Equal("hdx-27", tote.Str("id"));
        Assert.Equal(15.25m, tote.GetProperty("heightWithLid").GetDecimal());
        Assert.Equal(1.25m, tote.GetProperty("rimThickness").GetDecimal());
        var board = reference.GetProperty("stock").GetProperty("1x12");
        Assert.Equal(0.75m, board.GetProperty("actualThickness").GetDecimal());
        Assert.Equal([96m, 120m, 144m], board.Items("lengthsAvailable").Select(l => l.GetDecimal()));
    }

    [Fact]
    public async Task ST08_AC4_AnErrorReturns200InvalidWithEmptyModel()
    {
        var result = await Configure("""{ "inputs": { "width": "45" } }""");

        Assert.Equal("invalid", result.Str("outcome"));
        var error = Assert.Single(result.Items("validation"));
        Assert.Equal("error", error.Str("severity"));
        Assert.Equal("SHELF_TOO_WIDE", error.Str("code"));
        Assert.Equal("width", error.Str("inputKey"));
        Assert.False(string.IsNullOrEmpty(error.Str("message")));
        Assert.Equal(45m, error.GetProperty("values").GetProperty("width").GetDecimal());

        Assert.Empty(result.Items("parts"));
        Assert.Empty(result.Items("hardware"));
        Assert.Empty(result.Items("steps"));
        Assert.Empty(result.Items("summary"));

        // Everything but the model is still there, so the form can show what to fix.
        Assert.Equal("45", result.GetProperty("inputs").Str("width"));
        Assert.Equal("greenmade-27", result.GetProperty("reference").GetProperty("totes").GetProperty("tote").Str("id"));
    }

    [Fact]
    public async Task ST08_Req3_WarningsComeBackWithAnOkResult()
    {
        var result = await Configure("""{ "inputs": { "width": "40" } }""");

        Assert.Equal("ok", result.Str("outcome"));
        Assert.Equal("warning", Assert.Single(result.Items("validation")).Str("severity"));
        Assert.NotEmpty(result.Items("parts"));
    }

    [Fact]
    public async Task ST08_AC5_ATypedValueIsSnappedAndReported()
    {
        var result = await Configure("""{ "inputs": { "width": "30.3" } }""");

        Assert.Equal("30.5", result.GetProperty("inputs").Str("width"));
        var notice = Assert.Single(result.Items("notices"));
        Assert.Equal("snapped", notice.Str("kind"));
        Assert.Equal("width", notice.Str("inputKey"));
        Assert.Equal("30.3", notice.Str("rawValue"));
        Assert.Equal("30.5", notice.Str("usedValue"));
        Assert.False(string.IsNullOrEmpty(notice.Str("message")));

        Assert.Equal("30 1/2\"", result.Items("summary")[0].Str("text"));
        Assert.Equal("29\"", result.Items("parts")[2].Str("lengthText"));   // 30.5 − 2 × 3/4
    }

    [Fact]
    public async Task PlanPageST03_AC3_InchInputsComeBackAsATapeMeasureReadsThemToo()
    {
        var result = await Configure("""{ "inputs": { "width": "30.3", "shelves": "2" } }""");

        Assert.Equal("30.5", result.GetProperty("inputs").Str("width"));   // still the value that is sent back
        var text = result.GetProperty("inputText");
        Assert.Equal("30 1/2", text.Str("width"));
        Assert.False(text.TryGetProperty("shelves", out _));   // a count has no inch text
    }

    [Fact]
    public async Task ST08_Req3_JsonNumbersAreAcceptedLikeStrings()
    {
        var result = await Configure("""{ "inputs": { "width": 30.3, "shelves": 2 } }""");

        Assert.Equal("30.5", result.GetProperty("inputs").Str("width"));
        Assert.Equal("2", result.GetProperty("inputs").Str("shelves"));
        Assert.Equal("30.3", Assert.Single(result.Items("notices")).Str("rawValue"));
    }

    [Fact]
    public async Task ST08_Req3_AJsonNumberInExponentFormIsAcceptedToo()
    {
        var result = await Configure("""{ "inputs": { "width": 3.03e1 } }""");

        Assert.Equal("30.5", result.GetProperty("inputs").Str("width"));
        Assert.Equal("snapped", Assert.Single(result.Items("notices")).Str("kind"));
    }

    [Fact]
    public async Task ST08_Req3_AnUnexpectedFailureIs500ProblemDetails()
    {
        using var app = new ApiFactory { Plans = [new FailingPlan()] };

        var response = await app.CreateClient().PostRaw("/api/v1/plans/failing-plan/configure", "{}");

        await Http.AssertProblem(response, HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task ST08_Req3_AnEmptyBodyObjectUsesEveryDefault()
    {
        var result = await Configure("{}");

        Assert.Equal("ok", result.Str("outcome"));
        Assert.Equal("30", result.GetProperty("inputs").Str("width"));
    }

    [Fact]
    public async Task ST08_Req3_GroupItemsAreSentUnderGroups()
    {
        var result = await Configure(
            """{ "inputs": { "wheels": "false" }, "groups": { "bins": [ { "tote": "hdx-27", "height": "7" } ] } }""",
            "/api/v1/plans/form-plan/configure");

        Assert.Equal("ok", result.Str("outcome"));
        var inputs = result.GetProperty("inputs");
        Assert.Equal("false", inputs.Str("wheels"));
        Assert.Equal("hdx-27", inputs.Str("bins[0].tote"));
        Assert.Equal("7", inputs.Str("bins[0].height"));
        Assert.Equal("hdx-27", result.GetProperty("reference").GetProperty("totes").GetProperty("bins[0].tote").Str("id"));
    }

    [Fact]
    public async Task ST08_Req3_DecimalsAreJsonNumbers()
    {
        var result = await Configure("{}");

        var side = result.Items("parts")[0];
        Assert.Equal(JsonValueKind.Number, side.GetProperty("length").ValueKind);
        Assert.Equal(JsonValueKind.Number, side.GetProperty("min").GetProperty("x").ValueKind);
        Assert.Equal(JsonValueKind.Number, result.Items("summary")[0].GetProperty("value").ValueKind);
    }

    [Theory]
    [InlineData("/api/v1/plans/no-such-plan/configure", """{ }""")]
    [InlineData(Url, """{ "version": 2 }""")]
    public async Task ST08_AC6_UnknownPlanOrVersionIs404ProblemDetails(string url, string body)
    {
        using var app = new ApiFactory();

        var response = await app.CreateClient().PostRaw(url, body);

        await Http.AssertProblem(response, HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("""{ "inputs": """)]                       // cut off
    [InlineData("""{ "inputs": { "width": [30] } }""")]    // a value that is neither text nor a number
    [InlineData("""{ "inputs": { "width": { } } }""")]
    [InlineData("""{ "version": "one" }""")]
    [InlineData("""{ "groups": { "bins": { } } }""")]      // a group must be a list of items
    public async Task ST08_Req3_MalformedJsonIs400ProblemDetails(string body)
    {
        using var app = new ApiFactory();

        var response = await app.CreateClient().PostRaw(Url, body);

        await Http.AssertProblem(response, HttpStatusCode.BadRequest);
    }

    /// <summary>A plan with a bug: generating throws.</summary>
    private sealed class FailingPlan : Plans.Core.Engine.IPlanGenerator
    {
        public Plans.Core.Engine.PlanIdentity Identity { get; } = new()
        {
            Id = "failing-plan", Version = 1, Name = "Failing plan", Status = Plans.Core.Engine.PlanStatus.Live,
            Access = Plans.Core.Engine.PlanAccess.Free, Build = Plans.Core.Engine.PlanBuild.BuiltAndTested, Category = "Test", Summary = "Test plan.", Position = 1,
            Area = Plans.Core.Engine.PlanArea.Workshop, Skill = Plans.Core.Engine.PlanSkill.Beginner, Time = "One day",
        };

        public Plans.Core.Inputs.InputSchema Schema { get; } = new([]);
        public IReadOnlyList<string> StockIds { get; } = [];

        public IReadOnlyList<Plans.Core.Results.ValidationMessage> Validate(Plans.Core.Inputs.NormalizedInputs inputs,
            Plans.Core.Reference.ReferenceValues reference) => [];

        public Plans.Core.Results.PlanResult Generate(Plans.Core.Inputs.NormalizedInputs inputs,
            Plans.Core.Reference.ReferenceValues reference) => throw new InvalidOperationException("A bug in the plan.");
    }

    private static void AssertVec(JsonElement vec, decimal x, decimal y, decimal z) =>
        Assert.Equal((x, y, z), (vec.GetProperty("x").GetDecimal(), vec.GetProperty("y").GetDecimal(), vec.GetProperty("z").GetDecimal()));
}
