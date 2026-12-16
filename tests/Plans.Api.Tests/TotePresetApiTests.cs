using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>EP-Tote-Wall/CR-11: the HDX, Commander and Member's Mark presets through the real API.</summary>
public class TotePresetApiTests
{
    private static ApiFactory App() => new()
    {
        Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
    };

    [Fact]
    public async Task CR11_AC1_TheToteInputListsGreenmadeThenHdxCommanderAndMembersMark()
    {
        using var app = App();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/tote-wall");

        Assert.Equal(["greenmade-27", "hdx-27", "commander-27", "members-mark-27"],
            plan.GetProperty("catalogs").Items("totes").Select(t => t.Str("id")));
    }

    [Theory]
    [InlineData("TW-GC-29")]
    [InlineData("TW-GC-30")]
    [InlineData("TW-GC-31")]
    public async Task CR11_AC2_EachNewGoldenCaseConfiguresWithNoErrors(string caseId)
    {
        var golden = ToteWallTestKit.Case(caseId);
        var expected = golden.GetProperty("expected");
        using var app = App();

        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure",
            JsonSerializer.Serialize(new { inputs = ToteWallTestKit.InputsOf(golden) }));

        Assert.Equal("ok", response.Str("outcome"));
        Assert.DoesNotContain(response.Items("validation"), m => m.Str("severity") == "error");
        Assert.Equal(
            expected.Items("validation").Select(m => (m.Str("severity"), m.Str("code"), m.Str("inputKey"))),
            response.Items("validation").Select(m => (m.Str("severity"), m.Str("code"), m.Str("inputKey"))));
    }

    [Fact]
    public async Task CR11_AC3_TheResponseCarriesTheHdxRowsSizesAndSaysItIsNotVerified()
    {
        using var app = App();

        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure",
            JsonSerializer.Serialize(new { inputs = new { tote = "hdx-27" } }));

        var tote = response.GetProperty("reference").GetProperty("totes").GetProperty("tote");
        Assert.Equal(
            ("hdx-27", 19.625m, 28.5m, 15.25m, 13.625m, 1.25m, false),
            (tote.Str("id"), tote.GetProperty("rimWidth").GetDecimal(), tote.GetProperty("depth").GetDecimal(),
                tote.GetProperty("heightWithLid").GetDecimal(), tote.GetProperty("lipHeight").GetDecimal(),
                tote.GetProperty("rimThickness").GetDecimal(), tote.GetProperty("verified").GetBoolean()));
    }
}
