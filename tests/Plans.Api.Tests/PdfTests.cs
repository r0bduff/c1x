using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.ColdFrame;
using Plans.Core.Tests.FileCabinetWorkbench;
using Plans.Core.Tests.ToteWall;
using Plans.Core.Units;
using Plans.Pdf;
using UglyToad.PdfPig;

namespace Plans.Api.Tests;

/// <summary>
/// EP-Builds-and-Guide/ST-08: what the PDF holds, and the endpoint's answers that never reach the database. The rest of
/// the endpoint: <c>PdfDatabaseTests</c>.
/// </summary>
public sealed class PdfTests
{
    private static readonly DateOnly Day = new(2026, 12, 23);

    [Fact]
    public void ST08_AC1_ThePdfTextHoldsEveryCutListLineAndEveryStepTitle()
    {
        var (build, schema) = ToteWall();
        var pdf = PlanPdf.Build(build, schema, orderNumber: null, Day);
        var text = TextOf(pdf);

        using var document = PdfDocument.Open(pdf);
        var page = document.GetPage(1);
        Assert.Equal((612, 792), ((int)Math.Round(page.Width), (int)Math.Round(page.Height)));   // US Letter

        var lines = build.Result!.Parts.Where(p => p.Role == PartRole.Cut).GroupBy(p => p.PartNumber).ToList();
        Assert.Equal(5, lines.Count);
        foreach (var line in lines)
        {
            var part = line.First();
            Assert.Contains(Squash($"{line.Count()}{InchFormatter.Format(part.Length)} × {InchFormatter.Format(part.Width)} × "
                + $"{InchFormatter.Format(part.Thickness)}{build.Reference!.Stock[part.Stock].DisplayName}"), text);
        }
        Assert.All(build.Result.Steps, step =>
        {
            Assert.Contains(Squash($"{step.Number}. {step.Title}"), text);
            Assert.Contains(Squash(step.Caption!), text);
        });
        Assert.Contains(Squash("Stand the frames · 2 people"), text);

        // The pages in their order.
        var order = new[] { "Overall size", "Shopping list", "Cut list", "Cutting diagram", "Steps" }
            .Select(heading => text.IndexOf(Squash(heading), StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, order);
        Assert.Equal(order.Order(), order);
        var estimate = (build.Shopping!.Estimate / 100m).ToString("#,##0.00", System.Globalization.CultureInfo.InvariantCulture);
        Assert.Contains(Squash($"Home Depot estimate: ${estimate}"), text);
    }

    [Fact]
    public void ST08_AC2_TheCuttingDiagramHasEveryBoardAndEveryPiecesLetter()
    {
        var (build, schema) = ToteWall();
        using var document = PdfDocument.Open(PlanPdf.Build(build, schema, orderNumber: null, Day));
        var pages = document.GetPages().SkipWhile(p => !p.Text.Contains("Cutting diagram"))
            .TakeWhile(p => !p.Text.Contains("Check your tote")).ToList();
        var words = pages.SelectMany(p => p.GetWords()).Select(w => w.Text).ToList();

        var boards = build.Layout!.Stocks.Sum(s => s.Boards.Count);
        Assert.Equal(boards, Regex.Count(string.Concat(pages.Select(p => Squash(p.Text))), @"board\d+of\d+"));
        var pieces = build.Layout.Stocks.SelectMany(s => s.Boards).SelectMany(b => b.Pieces).ToList();
        Assert.All(pieces.GroupBy(p => p.Letter!), letter =>
            Assert.Equal(letter.Sum(p => p.Parts), words.Count(w => w == letter.Key)));
    }

    [Theory]
    [InlineData("", "https://www.cutonce.build/tote-wall", null)]
    // Typed defaults are left out of the address, as the plan page leaves them.
    [InlineData("rows=4&bays=3&gap=1.5&tote=greenmade-27", "https://www.cutonce.build/tote-wall?bays=3&rows=4", "Bays: 3")]
    public void ST08_AC5_TheCoverShowsTheOverallSizeAndTheAddressThePlanPageBuilds(string query, string address, string? change)
    {
        var raw = query.Split('&', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('='))
            .ToDictionary(p => p[0], p => p[1]);
        var (build, schema) = ToteWall(raw);

        var cover = CoverOf(PlanPdf.Build(build, schema, orderNumber: null, Day));

        var size = build.Extent!.Value.Size;
        Assert.Contains(Squash(
            $"{InchFormatter.Format(size.X)} W × {InchFormatter.Format(size.Y)} H × {InchFormatter.Format(size.Z)} D"), cover);
        Assert.Contains(address + "Made", cover);
        Assert.Contains(Squash("Version 1"), cover);
        Assert.Contains(Squash("Made December 23, 2026"), cover);
        if (change is null)
            Assert.DoesNotContain(Squash("Changed from the standard build"), cover);
        else
            Assert.Contains(Squash(change), cover);
    }

    [Fact]
    public void ST08_AC6_APaidWallHungPlansPdfHasItsOrderNoticeCutNotesAndSheets()
    {
        var (build, schema) = Default(new Core.Plans.PowerWall.PowerWallV1(), Core.Tests.PowerWall.PowerWallTests.ReferenceData());

        var pdf = PlanPdf.Build(build, schema, "C1X-ST0801", Day);
        var text = TextOf(pdf);

        var cover = CoverOf(pdf);
        Assert.Contains("OrderC1X-ST0801", cover);
        Assert.Contains(Squash(PlanIdentity.WallHungNotice), cover);
        var noted = build.Result!.Parts.Where(p => p.Role == PartRole.Cut && p.Cuts.Count > 0).ToList();
        Assert.NotEmpty(noted);
        if (noted.Select(CutNotes.For).FirstOrDefault(n => n is not null) is { } angled)
            Assert.Contains(Squash(angled), text);
        if (noted.Any(p => p.Cuts.OfType<Slot>().Any()))
            Assert.Contains("wide×", text);
        var sheets = build.Layout!.Sheets.Sum(s => s.Sheets.Count);
        Assert.True(sheets > 0);
        Assert.Equal(sheets, Regex.Count(text, @"sheet\d+of\d+"));
        if (build.Result.Steps.Any(s => s.Anchor))
            Assert.Contains(Squash("Anchor: tick only when it's into the studs"), text);

        var (tote, toteSchema) = ToteWall();
        var toteCover = CoverOf(PlanPdf.Build(tote, toteSchema, orderNumber: null, Day));
        Assert.DoesNotContain("Order", toteCover);
        Assert.DoesNotContain(Squash(PlanIdentity.WallHungNotice), toteCover);
    }

    [Fact]
    public void ST08_AC7_TheDefaultPdfOfEachReleasedPlanBuildsInUnderThreeSeconds()
    {
        foreach (var (build, schema) in new[]
                 {
                     ToteWall(),
                     Default(new Core.Plans.PowerWall.PowerWallV1(), Core.Tests.PowerWall.PowerWallTests.ReferenceData()),
                     Default(new Core.Plans.FileCabinetWorkbench.FileCabinetWorkbenchV1(), FileCabinetWorkbenchTestKit.ReferenceData()),
                     Default(new Core.Plans.ColdFrame.ColdFrameV1(), ColdFrameTestKit.ReferenceData()),
                 })
        {
            var clock = Stopwatch.StartNew();
            var pdf = PlanPdf.Build(build, schema, orderNumber: null, Day);
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(3), $"{build.Plan!.Id} took {clock.Elapsed}.");
            Assert.Equal("%PDF"u8.ToArray(), pdf[..4]);
        }
    }

    [Fact]
    public void ST08_Req1_ALockedPreviewMakesNoPdf()
    {
        var plan = new Core.Plans.PowerWall.PowerWallV1();
        var locked = new PlanEngine(new PlanCatalog([plan], released: [plan.Identity.Id]), Core.Tests.PowerWall.PowerWallTests.ReferenceData())
            .Configure(plan.Identity.Id, null, RawInputs.Empty);

        Assert.Throws<ArgumentException>(() => PlanPdf.Build(locked, plan.Schema, null, Day));
    }

    [Theory]
    [InlineData("test-shelf", "")]           // paid and not switched on: unreleased in production
    [InlineData("no-such-plan", "test-shelf")]
    public async Task ST08_AC4_AnUnreleasedPlanAnswers404(string planId, string released)
    {
        using var app = new ApiFactory { Plans = [new Core.Tests.Engine.TestShelfPlan(paid: true)], Released = released, Environment = "Production" };
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync($"/api/v1/plans/{planId}/pdf", new { });

        await Http.AssertProblem(response, HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-key")]
    public async Task ST08_AC8_APaidPlanWithNoDeviceKeyAnswers404(string? key)
    {
        using var app = new ApiFactory { Plans = [new Core.Tests.Engine.TestShelfPlan(paid: true)] };
        using var client = app.CreateClient();
        if (key is not null)
            client.DefaultRequestHeaders.Add("X-Device-Key", key);

        using var response = await client.PostAsJsonAsync("/api/v1/plans/test-shelf/pdf", new { });

        await Http.AssertProblem(response, HttpStatusCode.NotFound);
        Assert.Null(response.Content.Headers.ContentDisposition);
    }

    [Fact]
    public async Task ST08_AC8_TheFreePlanWithNoDeviceKeyAnswers403NeedsEmail()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        // An input that can't be built still asks for the email first (Req 1's order).
        using var response = await client.PostAsJsonAsync("/api/v1/plans/test-shelf/pdf", new { inputs = new { width = 45 } });

        await Http.AssertProblem(response, HttpStatusCode.Forbidden);
        Assert.Contains("\"code\":\"PDF_NEEDS_EMAIL\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ST08_Req6_TheOpenApiDocumentDescribesThePdfEndpoint()
    {
        using var app = new ApiFactory { Environment = "Development" };

        var document = await app.CreateClient().GetJson("/openapi/v1.json");

        var responses = document.GetProperty("paths").GetProperty("/api/v1/plans/{id}/pdf").GetProperty("post").GetProperty("responses");
        Assert.True(responses.GetProperty("200").GetProperty("content").TryGetProperty("application/pdf", out _));
        Assert.True(responses.TryGetProperty("403", out _));
    }

    private static (ConfigureResult Build, InputSchema Schema) ToteWall(IReadOnlyDictionary<string, string>? inputs = null) =>
        Default(new Core.Plans.ToteWall.ToteWallV1(), ToteWallTestKit.ReferenceData(), inputs);

    private static (ConfigureResult Build, InputSchema Schema) Default(
        IPlanGenerator plan, IReferenceDataProvider data, IReadOnlyDictionary<string, string>? inputs = null)
    {
        var build = new PlanEngine(new PlanCatalog([plan], released: [plan.Identity.Id]), data).Configure(
            plan.Identity.Id, null, new RawInputs { Values = inputs ?? RawInputs.Empty.Values }, owned: true);
        Assert.Equal(ConfigureOutcome.Ok, build.Outcome);
        return (build, plan.Schema);
    }

    /// <summary>A PDF breaks lines where it likes, so text is compared with all white space taken out.</summary>
    private static string Squash(string text) => Regex.Replace(text, @"\s+", "");

    private static string TextOf(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        // The page footer is drawn between one page's content and the next's: left in, it never splits a line.
        return Squash(string.Concat(document.GetPages().Select(p => p.Text)));
    }

    private static string CoverOf(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return Squash(document.GetPage(1).Text);
    }
}
