using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Core.Tests.Engine;

namespace Plans.Api.Tests;

/// <summary>EP-Plan-Engine/CR-16 Req 6: the configure response's <c>checks</c> list.</summary>
public class ChecksApiTests
{
    private static async Task<JsonElement> Configure(IPlanGenerator plan, string body = """{ "inputs": {} }""")
    {
        using var app = new ApiFactory { Plans = [plan] };
        return await app.CreateClient().PostJson($"/api/v1/plans/{plan.Identity.Id}/configure", body);
    }

    [Fact]
    public async Task CR16_AC1_ChecksComeBackInOrderWithCodeStatusTitleAndDetail()
    {
        var result = await Configure(new ChecksPlan());

        var checks = result.Items("checks");
        Assert.Equal(["SHELF_LEVEL", "SHELF_SAG", "SHELF_TOO_WIDE"], checks.Select(c => c.Str("code")));
        Assert.Equal(["ok", "warn", "fail"], checks.Select(c => c.Str("status")));
        Assert.Equal(["Shelves are level", "Shelves may sag", "Too wide to build"], checks.Select(c => c.Str("title")));
        Assert.Equal(["0\" off", "40\" span", "4\" over"], checks.Select(c => c.Str("detail")));
        Assert.Equal(JsonValueKind.Null, checks[0].GetProperty("inputKey").ValueKind);
        Assert.Equal("width", checks[1].Str("inputKey"));
        Assert.Equal(40m, checks[1].GetProperty("values").GetProperty("width").GetDecimal());
        Assert.All(checks, c => Assert.Equal(JsonValueKind.Null, c.GetProperty("view").ValueKind));
        Assert.All(checks, c => Assert.Equal(JsonValueKind.Null, c.GetProperty("limit").ValueKind));
        Assert.Equal("invalid", result.Str("outcome"));   // the fail is an error
    }

    [Fact]
    public async Task CR16_AC2_ValidationHoldsTheWarnAndFailButNotTheOk()
    {
        var result = await Configure(new ChecksPlan());

        var validation = result.Items("validation");
        Assert.Equal([("warning", "SHELF_SAG"), ("error", "SHELF_TOO_WIDE")],
            validation.Select(m => (m.Str("severity"), m.Str("code"))));
        Assert.Equal(["Shelves wider than 36\" may sag.", "A shelf wider than 44\" will sag under totes."],
            validation.Select(m => m.Str("message")));
        // Validation messages keep exactly their old fields.
        Assert.Equal(["severity", "code", "inputKey", "message", "values"],
            validation[0].EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public async Task CR16_AC3_APlanWithNoChecksReturnsAnEmptyList()
    {
        using var app = new ApiFactory();
        var result = await app.CreateClient().PostJson("/api/v1/plans/test-shelf/configure", """{ "inputs": { "width": "30" } }""");

        Assert.Equal("ok", result.Str("outcome"));
        Assert.Empty(result.Items("checks"));
        Assert.Empty(result.Items("validation"));
        Assert.NotEmpty(result.Items("parts"));
    }

    [Fact]
    public async Task CR16_AC5a_ASizeLimitCheckCarriesItsLimitAndDoesNotBlock()
    {
        var result = await Configure(ChecksPlan.TooTall());

        Assert.Equal("ok", result.Str("outcome"));
        var check = Assert.Single(result.Items("checks"));
        Assert.Equal(("CEILING_EXCEEDED", "fail", "ceilingHeight"), (check.Str("code"), check.Str("status"), check.Str("inputKey")));
        Assert.Equal(("Too tall for your ceiling", "12 1/2\" over"), (check.Str("title"), check.Str("detail")));
        var limit = check.GetProperty("limit");
        Assert.Equal(("y", 72m, "72\"", "Max height"),
            (limit.Str("axis"), limit.GetProperty("value").GetDecimal(), limit.Str("valueText"), limit.Str("label")));
        Assert.Equal("warning", Assert.Single(result.Items("validation")).Str("severity"));
    }

    [Fact]
    public async Task CR16_AC7_ConfigureResponseDtoMapsAPassOnlyToTheChecks()
    {
        var result = await Configure(new ChecksPlan { Checks = [ChecksPlan.Ok] });

        Assert.Equal("ok", result.Str("outcome"));
        Assert.Empty(result.Items("validation"));
        Assert.Equal("ok", Assert.Single(result.Items("checks")).Str("status"));
    }

    [Fact]
    public void CR16_AC7_ValidationMessageDtoRefusesAPass() =>
        Assert.Throws<ArgumentException>(() => Contracts.ValidationMessageDto.From(ChecksPlan.Ok));

    [Fact]
    public async Task CR16_Req1_ACheckWithNoTitleShowsItsMessage()
    {
        // test-shelf at 40" predates CR-16: its warning has no title or detail of its own.
        using var app = new ApiFactory();
        var result = await app.CreateClient().PostJson("/api/v1/plans/test-shelf/configure", """{ "inputs": { "width": "40" } }""");

        var check = Assert.Single(result.Items("checks"));
        Assert.Equal(("warn", "Shelves wider than 36\" may sag; consider a centre support."), (check.Str("status"), check.Str("title")));
        Assert.Equal(JsonValueKind.Null, check.GetProperty("detail").ValueKind);
    }
}
