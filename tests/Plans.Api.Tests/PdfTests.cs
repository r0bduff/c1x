using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests;
using Plans.Core.Tests.ColdFrame;
using Plans.Core.Tests.FileCabinetWorkbench;
using Plans.Core.Tests.ToteWall;
using Plans.Core.Units;
using Plans.Pdf;
using UglyToad.PdfPig;

namespace Plans.Api.Tests;

/// <summary>
/// EP-Builds-and-Guide/ST-08 and ST-09: what the PDF holds and pictures, and the endpoint's answers that never reach the database. The rest of
/// the endpoint: <c>PdfDatabaseTests</c>.
/// </summary>
public sealed class PdfTests
{
    private static readonly DateOnly Day = new(2026, 12, 23);

    [Fact]
    public void ThePdfNamesALetterAsThePageDoes()
    {
        Assert.All(GoldenCases.Load("EP-Builds-and-Guide").GetProperty("partNames").EnumerateArray(), c =>
            Assert.Equal(c.GetProperty("expected").GetString(),
                PlanPdf.CommonName([.. c.GetProperty("names").EnumerateArray().Select(n => n.GetString()!)])));
    }

    [Fact]
    public void ST08_TheCoverLinksToTheSiteThatMadeIt()
    {
        var (build, schema) = ToteWall();

        Assert.Equal("https://uat.example/tote-wall", PlanPdf.PageAddress("tote-wall", build.Inputs, schema, new Uri("https://uat.example")));
        Assert.Equal("https://www.cutonce.build/tote-wall", PlanPdf.PageAddress("tote-wall", build.Inputs, schema));
    }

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
    public void PE40_APlanWithStepPicturesListsLumberAndHardwareApartAndMeasuresToItsCounter()
    {
        var (build, schema) = Default(new Core.Plans.FileCabinetWorkbench.FileCabinetWorkbenchV2(), FileCabinetWorkbenchTestKit.ReferenceData());
        using var document = PdfDocument.Open(PlanPdf.Build(build, schema, orderNumber: null, Day));
        var pages = document.GetPages().Select(p => Squash(p.Text)).ToList();

        Assert.Contains(Squash("128 1/4\" long × 37\" counter × 24 3/4\" deep"), pages[0]);
        var list = pages.Single(p => p.StartsWith("Shoppinglist", StringComparison.Ordinal));
        Assert.StartsWith("ShoppinglistLumberQty", list);
        Assert.InRange(list.IndexOf("HardwareQty", StringComparison.Ordinal), list.IndexOf(Squash("4x4"), StringComparison.Ordinal), list.IndexOf(Squash("Wood glue"), StringComparison.Ordinal));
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
        var (build, schema) = Default(new Core.Plans.PowerWall.PowerWallV2(), Core.Tests.PowerWall.PowerWallTestKit.ReferenceData());

        var pdf = PlanPdf.Build(build, schema, "C1X-ST0801", Day);
        var text = TextOf(pdf);

        var cover = CoverOf(pdf);
        Assert.Contains("OrderC1X-ST0801", cover);
        Assert.Contains(Squash(PlanIdentity.WallHungNotice), cover);
        var cut = build.Result!.Parts.Where(p => p.Role == PartRole.Cut).ToList();
        var angled = cut.Select(CutNotes.For).OfType<string>().ToList();
        Assert.NotEmpty(angled);
        Assert.All(angled, note => Assert.Contains(Squash(note), text));
        Assert.Contains(cut, p => p.Cuts.OfType<Slot>().Any());
        Assert.Contains("wide×", text);
        var sheets = build.Layout!.Sheets.Sum(s => s.Sheets.Count);
        Assert.True(sheets > 0);
        Assert.Equal(sheets, Regex.Count(text, @"sheet\d+of\d+"));
        Assert.Contains(build.Result.Steps, s => s.Anchor);
        Assert.Contains(Squash("Anchor: tick only when it's into the studs"), text);

        var (tote, toteSchema) = ToteWall();
        var toteCover = CoverOf(PlanPdf.Build(tote, toteSchema, orderNumber: null, Day));
        Assert.DoesNotContain("Order", toteCover);
        Assert.DoesNotContain(Squash(PlanIdentity.WallHungNotice), toteCover);
    }

    [Fact]
    public void ST08_AC7_TheDefaultPdfOfEachReleasedPlanBuildsInUnderThreeSeconds()
    {
        foreach (var (build, schema) in EveryPlan())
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
        var plan = new Core.Plans.PowerWall.PowerWallV2();
        var locked = new PlanEngine(new PlanCatalog([plan], released: [plan.Identity.Id]), Core.Tests.PowerWall.PowerWallTestKit.ReferenceData())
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

    [Fact]
    public void ST09_AC1_ThePdfHasAPictureOfEveryStepAndTheCoverAllVector()
    {
        var (build, schema) = GoldenToteWall();
        var (cover, steps) = PicturesOf(build);

        Assert.Equal(build.Result!.Steps.Count, steps.Count);
        Assert.All(steps.Append(cover), picture => Assert.NotEmpty(picture.Faces));
        Assert.All(steps, p => Assert.True(p.Width <= 180.01f && p.Height <= 180.01f, $"{p.Width} x {p.Height}"));
        Assert.True(cover.Width <= 432.01f && cover.Height <= 360.01f);
        // The cover is every part, in grey.
        Assert.Equal(build.Result.Parts.Select(p => p.Id).Order(), cover.Faces.Select(f => f.PartId).Distinct().Order());
        Assert.All(cover.Faces, f => Assert.Equal(PlanPictures.Grey, f.Stroke));

        using var document = PdfDocument.Open(PlanPdf.Build(build, schema, orderNumber: null, Day));
        var pages = document.GetPages().ToList();
        Assert.All(pages, page => Assert.Empty(page.GetImages()));
        Assert.True(pages[0].Paths.Count >= cover.Faces.Count);
        var orange = pages.SelectMany(p => p.Paths).Count(IsOrange);
        // Every step's solid orange faces are stroked paths (a dashed outline comes out as a fill; the logo adds its own).
        var solid = steps.Sum(s => s.Faces.Count(f => f.Stroke == PlanPictures.Orange && !f.Dashed));
        Assert.True(solid > 0 && orange >= solid, $"{orange} orange strokes for {solid} faces.");
    }

    [Fact]
    public void ST09_AC2_StepOneDrawsOnlyItsOwnPartsInOrange()
    {
        var (build, _) = GoldenToteWall();
        var step = build.Result!.Steps[0];

        var picture = PicturesOf(build).Steps[0];

        var own = build.Result.Parts.Where(p => p.Step == 1).Select(p => p.Id).Concat(step.WorksOn);
        Assert.Equal(own.Order(), picture.Faces.Select(f => f.PartId).Distinct().Order());
        Assert.All(picture.Faces, f => Assert.Equal(PlanPictures.Orange, f.Stroke));
    }

    [Fact]
    public void ST09_AC3_ALaterStepHasEarlierPartsGreyAndItsOwnOrange()
    {
        var (build, _) = GoldenToteWall();
        var parts = build.Result!.Parts.ToDictionary(p => p.Id);
        var pictures = PicturesOf(build).Steps;

        var step = build.Result.Steps.Single(s => s.TitleKey == "build-front-frame");
        var faces = pictures[step.Number - 1].Faces;

        Assert.All(faces, f => Assert.Equal(
            parts[f.PartId].Step == step.Number ? PlanPictures.Orange : PlanPictures.Grey, f.Stroke));
        Assert.All(faces, f => Assert.False(f.Dashed));
        // The parts so far and this step's, none of the later ones.
        Assert.Equal(build.Result.Parts.Where(p => p.Step <= step.Number).Select(p => p.Id).Order(),
            faces.Select(f => f.PartId).Distinct().Order());

        // A part a step works on is dashed orange.
        var cut = build.Result.Steps.Single(s => s.TitleKey == "cut-uprights");
        var worked = pictures[cut.Number - 1].Faces.Where(f => cut.WorksOn.Contains(f.PartId)).ToList();
        Assert.NotEmpty(worked);
        Assert.All(worked, f => Assert.True(f.Dashed && f.Stroke == PlanPictures.Orange));

        // One scale: a part drawn in two steps is drawn in the same place.
        var id = faces.First(f => f.Stroke == PlanPictures.Grey).PartId;
        var later = pictures[step.Number].Faces;
        Assert.Equal(PointsOf(faces, id), PointsOf(later, id));
    }

    [Fact]
    public void ST09_AC4_AStepViewFromTheSideDrawsASideView()
    {
        var plan = TestPlan([Block("board", 1) with { Length = 40, Width = 10, Thickness = 4 }],
            Step(1) with { View = new Vec3(1, 0, 0) });

        var picture = Assert.Single(PlanPictures.Steps(plan, new Vec3(0, 0, 1)));

        // From the right-hand side only the end shows: 4 deep by 10 tall, filling the box's height.
        var face = Assert.Single(picture.Faces);
        Assert.Equal(178f, Span(face.Points, p => p.Y), 0.01);
        Assert.Equal(178f * 4 / 10, Span(face.Points, p => p.X), 0.01);
    }

    [Fact]
    public void ST09_AC5_TheDefaultPdfOfEachReleasedPlanIsUnderTwoMegabytes()
    {
        foreach (var (build, schema) in EveryPlan())
        {
            var pdf = PlanPdf.Build(build, schema, orderNumber: null, Day);
            Assert.True(pdf.Length < 2 * 1024 * 1024, $"{build.Plan!.Id} is {pdf.Length} bytes.");
            var (cover, steps) = PicturesOf(build);
            var first = build.Result!.Parts.Where(p => p.Role is PartRole.Cut or PartRole.Reference).Min(p => p.Step ?? 1);
            Assert.All(steps.Skip(first - 1).Append(cover), picture => Assert.NotEmpty(picture.Faces));
        }
    }

    [Fact]
    public void ST09_AC6_ATurnedPartIsDrawnTurnedAClearPanelHasNoFillAndHardwareIsLeftOut()
    {
        var turn = Slope.FromDegrees(15);
        var plan = TestPlan(
            [
                Block("turned", 1) with { Length = 20, Width = 10, Thickness = 2, Rotation = new InPlaneRotation(turn, PartDimension.Length) },
                Block("panel", 1) with { Appearance = Appearance.Clear },
                Block("screw", 1) with { Role = PartRole.Hardware },
            ],
            Step(1) with { View = new Vec3(1, 0, 0) });

        var faces = Assert.Single(PlanPictures.Steps(plan, new Vec3(0, 0, 1))).Faces;

        Assert.DoesNotContain(faces, f => f.PartId == "screw");
        Assert.Contains(PlanPictures.Cover(plan, new Vec3(0, 0, 1)).Faces, f => f.PartId == "screw"); // Req 4: every part
        Assert.All(faces.Where(f => f.PartId == "panel"), f => Assert.Null(f.Fill));
        Assert.Contains(faces, f => f.PartId == "panel");
        // Seen along its length the turned blank is a tilted rectangle: four corners, no two level.
        var end = Assert.Single(faces, f => f.PartId == "turned");
        Assert.Equal("#FFFFFF", end.Fill);
        Assert.Equal(4, end.Points.Select(p => Math.Round(p.Y, 1)).Distinct().Count());
    }

    [Fact]
    public void ST09_AC7_AStepWithALayoutDrawsOnlyItsPiecesAndTheNextOneTheBuild()
    {
        var plan = TestPlan([Block("first", 1), Block("second", 2), Block("third", 3)],
            Step(1),
            Step(2) with { Layout = [Block("piece-a", 0), Block("piece-b", 0) with { Min = new Vec3(20, 0, 0) }] },
            Step(3));

        var pictures = PlanPictures.Steps(plan, new Vec3(0.6m, 0.35m, 1));

        Assert.Equal(["piece-a", "piece-b"], pictures[1].Faces.Select(f => f.PartId).Distinct().Order());
        Assert.All(pictures[1].Faces, f => Assert.Equal(PlanPictures.DarkGrey, f.Stroke));
        Assert.Equal(180f, Math.Max(pictures[1].Width, pictures[1].Height), 0.01); // its own scale: it fills the box
        Assert.Equal(["first", "second", "third"], pictures[2].Faces.Select(f => f.PartId).Distinct().Order());
    }

    [Fact]
    public void ST09_Req1_AClippedAndBeveledPartKeepsItsCutFaces()
    {
        var clipped = Block("clipped", 1) with
        {
            Length = 20, Width = 4, Thickness = 2,
            Cuts = [new Clip(ClipCorner.UMaxVMax, 4, 4), new Bevel(SlotEdge.VMax, Slope.FromDegrees(45), LongFace.Back)],
        };

        var front = PlanPictures.Cover(TestPlan([clipped]), new Vec3(0, 0, 1));

        // Head on: the front face, short a corner and the bevelled 2", and the slope beyond it.
        Assert.Equal(2, front.Faces.Count);
        var scale = (432f - 2) / 20;
        var heights = front.Faces.Select(f => Span(f.Points, p => p.Y) / scale).Order().ToList();
        Assert.Equal([2f, 2f], heights.Select(h => MathF.Round(h, 2)));
    }

    [Fact]
    public void ST09_Req1_ASmallPartInFrontOfABigOneIsPaintedOverIt()
    {
        // The block sits on the panel's front, low and to the left, so the panel's middle is nearer the eye than the block.
        var plan = TestPlan([
            Block("block", 1) with { Length = 2, Width = 2, Min = new Vec3(1, 1, 1) },
            Block("panel", 1) with { Length = 96, Width = 48 },
        ]);

        var painted = PlanPictures.Cover(plan, new Vec3(0.6m, 0.35m, 1)).Faces.ToList();

        // Only the panel's front, its widest and tallest face, is behind the block.
        var front = painted.Where(f => f.PartId == "panel")
            .MaxBy(f => Span(f.Points, p => p.X) * Span(f.Points, p => p.Y))!;
        Assert.True(painted.IndexOf(front) < painted.FindIndex(f => f.PartId == "block"));
    }

    private static (ConfigureResult Build, InputSchema Schema) GoldenToteWall() =>
        ToteWall(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01")));

    private static (Picture Cover, List<Picture> Steps) PicturesOf(ConfigureResult build) =>
        (PlanPictures.Cover(build.Result!, build.Plan!.DefaultView), PlanPictures.Steps(build.Result!, build.Plan.DefaultView));

    private static bool IsOrange(UglyToad.PdfPig.Graphics.PdfPath path) =>
        path.IsStroked && path.StrokeColor?.ToRGBValues() is var (r, g, b) && r > 0.9 && g is > 0.4 and < 0.55 && b < 0.3;

    private static List<System.Numerics.Vector2> PointsOf(IEnumerable<PictureFace> faces, string id) =>
        [.. faces.Where(f => f.PartId == id).SelectMany(f => f.Points).OrderBy(p => p.X).ThenBy(p => p.Y)];

    private static float Span(IReadOnlyList<System.Numerics.Vector2> points, Func<System.Numerics.Vector2, float> axis) =>
        points.Max(axis) - points.Min(axis);

    private static PlanResult TestPlan(IReadOnlyList<Part> parts, params AssemblyStep[] steps) =>
        new() { Parts = parts, Steps = steps };

    private static AssemblyStep Step(int number) => new() { Number = number, TitleKey = $"step-{number}", Title = $"Step {number}" };

    /// <summary>A 10 x 4 x 1 board standing against the wall: length along X, width up.</summary>
    private static Part Block(string id, int step) => new()
    {
        Id = id, PartNumber = id, Name = id, Role = PartRole.Cut, Stock = "1x4", Length = 10, Width = 4, Thickness = 1,
        Min = new Vec3(0, 0, 0), Orientation = new Orientation(PartDimension.Length, PartDimension.Width, PartDimension.Thickness),
        Appearance = Appearance.Lumber, Assemble = AssembleStyle.Drop, Step = step,
    };

    private static (ConfigureResult Build, InputSchema Schema)[] EveryPlan() =>
    [
        ToteWall(),
        Default(new Core.Plans.PowerWall.PowerWallV2(), Core.Tests.PowerWall.PowerWallTestKit.ReferenceData()),
        Default(new Core.Plans.FileCabinetWorkbench.FileCabinetWorkbenchV2(), FileCabinetWorkbenchTestKit.ReferenceData()),
        Default(new Core.Plans.ColdFrame.ColdFrameV1(), ColdFrameTestKit.ReferenceData()),
    ];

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
