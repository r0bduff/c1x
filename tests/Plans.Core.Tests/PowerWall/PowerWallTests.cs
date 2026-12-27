using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.PowerWall;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using Plans.Core.Units;
using static Plans.Core.Tests.FileCabinetWorkbench.FileCabinetWorkbenchTestKit;

namespace Plans.Core.Tests.PowerWall;

/// <summary>EP-Power-Wall/ST-01. AC1 is in <c>PowerWallApiTests</c>; AC16's shopping lines are in <c>PowerWallShoppingTests</c>.</summary>
public class PowerWallTests
{
    private static readonly JsonElement Golden = GoldenCases.Load("EP-Power-Wall");

    private static IEnumerable<JsonElement> AllCases => Golden.GetProperty("cases").EnumerateArray();

    public static TheoryData<string> Cases => [.. AllCases.Select(c => c.GetProperty("id").GetString()!)];

    private static IEnumerable<string> OkIds =>
        AllCases.Where(c => Expected(c).GetProperty("outcome").GetString() == "ok").Select(c => c.GetProperty("id").GetString()!);

    public static TheoryData<string> OkCases => [.. OkIds];

    private static JsonElement Expected(JsonElement c) => c.GetProperty("expected");

    private static JsonElement Case(string id) => AllCases.Single(c => c.GetProperty("id").GetString() == id);

    /// <summary>The plan's stock and hardware as they are seeded; the API tests use it too.</summary>
    public static InMemoryReferenceDataProvider ReferenceData(decimal sheetLength = 96m) => new(
        [InMemoryReferenceDataProvider.Greenmade27],
        [Sheet(PowerWallV1.PlywoodStock, 0.71875m, 48m, sheetLength), Sheet(PowerWallV2.CabinetPlywood, 0.71875m, 48m, sheetLength), Board(PowerWallV1.LipStock, 0.75m, 1.5m, 96m)],
        hardware: [.. new[] { "wood-glue", "wood-screw-1-5-8in", "wood-screw-1-1-4in", "wall-screw", "exterior-screw-3-1-2in" }
            .Select(code => new HardwareSpec(code, null, InMemoryReferenceDataProvider.PricedOffer(100)))], tools: [.. new PowerWallV2().ToolIds.Select(ReadTool)]);

    private static ConfigureResult Configure(string id, decimal sheetLength = 96m)
    {
        var raw = Case(id).GetProperty("inputs").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);
        return new PlanEngine(new PlanCatalog([new PowerWallV1()], released: [PowerWallV1.Id]), ReferenceData(sheetLength))
            .Configure(PowerWallV1.Id, version: null, new RawInputs { Values = raw }, owned: true);
    }

    private static IReadOnlyList<Part> Parts(string id) => Configure(id).Result!.Parts;

    private static Part Get(IReadOnlyList<Part> parts, string id) => parts.Single(p => p.Id == id);

    private static decimal Max(Part p, Axis axis) => p.Min.Along(axis) + p.Size.Along(axis);

    private static decimal Number(JsonElement e, string name) => e.GetProperty(name).GetDecimal();

    private static decimal[] Studs(JsonElement expected) =>
        [.. expected.GetProperty("studsUsed").EnumerateArray().Select(s => s.GetDecimal())];

    private static decimal Summary(ConfigureResult result, string key) =>
        result.Result!.Summary.OfType<SingleSummaryValue>().Single(s => s.Key == key).Value;

    private static readonly decimal Cos = 4m / DecimalMath.Sqrt(17m);

    // ---- inputs ---------------------------------------------------------------------------------

    [Fact]
    public void ST01_AC2_TheInputsAreRequirement4sWithTheSharedWallInputs()
    {
        var schema = new PowerWallV1().Schema;

        Assert.Empty(schema.Check());
        Assert.Equal(
            [
                "slots|Rack|Tools|count 6 2..12 step 1|One slot per tool.",
                "slotPitch|Rack|Slot spacing|in 4.5 4..8 step 0.25|Centre to centre. Match your widest tool head.",
                "depth|Rack|Depth|in 10 9.5..14 step 0.25|Front edge to the wall side of the backer.",
                "toolHeight|Rack|Tool height|in 6 5..9 step 0.25|Clear height above the bottom, under the charger shelf's low front edge.",
                "chargerGap|Rack|Charger gap|in 6.5 5..12 step 0.25|Clear height from the charger shelf to the top shelf.",
                "kit|Gear|Battery kit|red of red=Red 18V kit,yellow=Yellow 20V kit,teal=Teal 18V kit|Pick the kit closest to your packs.",
                "chargers|Gear|Chargers|count 2 1..3 step 1|",
                "studSpacing|Wall|Stud spacing|16 of 16=16 in on centre,24=24 in on centre|Measure from the centre of one stud to the centre of the next.",
                "firstStud|Wall|Stud offset|in 2 0..24 step 0.0625|Measure from the build's left end to the centre of any stud within 24 inches to the right.",
                "freeWall|Wall|Free wall width|in  24..240 step 0.5|Enter how much clear wall width you have, or leave this blank.",
            ],
            schema.Inputs.Select(input => $"{input.Key}|{input.Group}|{input.Label}|" + input switch
            {
                NumberInput n => FormattableString.Invariant(
                    $"{(n.Unit == NumberUnit.Count ? "count" : "in")} {n.Default:0.####} {n.Min:0.####}..{n.Max:0.####} step {n.Step:0.####}|{n.Help}"),
                ChoiceInput c => $"{c.Default} of {string.Join(",", c.Options.Select(o => $"{o.Value}={o.Label}"))}|{c.Help}",
                _ => "?",
            }));
        Assert.True(((NumberInput)schema.Inputs[^1]).Optional);
    }

    // ---- golden cases ---------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Cases))]
    public void ST01_AC3_OutcomeAndValidationMatchTheGoldenCase(string id)
    {
        var expected = Expected(Case(id));
        var result = Configure(id);

        Assert.Equal(expected.GetProperty("outcome").GetString(), result.Outcome.ToString().ToLowerInvariant());
        Assert.Equal(
            expected.GetProperty("validation").EnumerateArray().Select(m => (
                m.GetProperty("severity").GetString()!, m.GetProperty("code").GetString()!, m.GetProperty("inputKey").GetString())),
            result.Validation.Select(m => (m.Severity.ToString().ToLowerInvariant(), m.Code, m.InputKey)));
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST01_AC4_TheSummaryMatchesTheGoldenCase(string id)
    {
        var expected = Expected(Case(id));
        var result = Configure(id);

        foreach (var key in new[] { "overallWidth", "overallHeight", "overallDepth", "toolCount", "chargerCount", "sparePackCount", "plywoodArea" })
            Assert.Equal(Number(expected, key), Summary(result, key));
        Assert.Equal(Studs(expected).Length, Summary(result, "studCount"));
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST01_AC5_TheCutPartsMatchTheGoldenCutList(string id)
    {
        var cutList = Parts(id).Where(p => p.Role == PartRole.Cut)
            .GroupBy(p => p.PartNumber)
            .Select(g => (
                Number: g.Key, Letter: g.First().Letter!, g.First().Stock, Qty: g.Count(),
                g.First().Length, g.First().Width, g.First().Thickness))
            .OrderBy(row => row.Number, StringComparer.Ordinal);

        Assert.Equal(
            Expected(Case(id)).GetProperty("cutList").EnumerateArray().Select(row => (
                Number: row.GetProperty("partNumber").GetString()!, Letter: row.GetProperty("letter").GetString()!,
                Stock: row.GetProperty("stock").GetString()!, Qty: row.GetProperty("qty").GetInt32(),
                Length: Number(row, "length"), Width: Number(row, "width"), Thickness: Number(row, "thickness")))
                .OrderBy(row => row.Number, StringComparer.Ordinal),
            cutList);
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST01_AC6_TheGearAndScrewHeadsMatchTheGoldenCase(string id)
    {
        var expected = Expected(Case(id));
        var reference = expected.GetProperty("reference");
        var parts = Parts(id);
        var groups = parts.Where(p => p.Role == PartRole.Reference).GroupBy(p => p.Group!)
            .Select(g => (Group: g.Key, g.First().Stock)).ToList();

        var tools = reference.GetProperty("tools");
        foreach (var (name, stock) in new[] { ("drill", "drill"), ("impact", "impact-driver"), ("multi", "multi-tool"), ("grinder", "grinder") })
            Assert.Equal(tools.GetProperty(name).GetInt32(), groups.Count(g => g.Stock == stock));
        Assert.Equal(reference.GetProperty("chargers").GetInt32(), groups.Count(g => g.Stock == "charger"));
        Assert.Equal(reference.GetProperty("packsOnChargers").GetInt32(), groups.Count(g => g.Group.StartsWith("charger-pack-", StringComparison.Ordinal)));
        Assert.Equal(reference.GetProperty("sparePacks").GetInt32(), groups.Count(g => g.Group.StartsWith("spare-pack-", StringComparison.Ordinal)));
        Assert.Equal(reference.GetProperty("powerStrip").GetInt32(), groups.Count(g => g.Stock == "power-strip"));
        Assert.Equal(reference.GetProperty("bitCases").GetInt32(), groups.Count(g => g.Stock == "bit-case"));
        Assert.Equal(2 * Studs(expected).Length, parts.Count(p => p.Role == PartRole.Hardware));
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST01_AC7_HeightsSlotsAndTheCordHoleMatchThePartsAndCuts(string id)
    {
        var expected = Expected(Case(id));
        var heights = expected.GetProperty("heights");
        var parts = Parts(id);
        var (bottom, shelf, top) = (Get(parts, "bottom"), Get(parts, "charger-shelf"), Get(parts, "top-shelf"));
        var (side, unit, wall) = (Get(parts, "side-left"), Get(parts, "unit-cleat"), Get(parts, "wall-cleat"));

        Assert.Equal(Number(heights, "slottedBottomUnderside"), bottom.Min.Y);
        // The turned shelf's box reaches its back bottom edge plus its thickness times the turn's cosine.
        Assert.Equal(Number(heights, "chargerShelfBackBottom"), Math.Round(Max(shelf, Axis.Y) - shelf.Thickness * Cos, 12));
        Assert.Equal(Number(heights, "topShelfUnderside"), top.Min.Y);
        Assert.Equal(Number(heights, "rackTop"), Max(side, Axis.Y));
        Assert.Equal(Number(heights, "rackCleatTop"), Max(unit, Axis.Y));
        Assert.Equal(Number(heights, "wallCleatBottom"), wall.Min.Y);
        Assert.Equal(Number(heights, "cordHoleCentre"), side.Min.Y + Assert.IsType<Hole>(Assert.Single(side.Cuts)).U);
        var seatedPackTop = parts.Where(p => p.Id.StartsWith("charger-pack-", StringComparison.Ordinal)).Max(p => Max(p, Axis.Y));
        Assert.Equal((double)Number(heights, "roomOverSeatedPack"), (double)(top.Min.Y - seatedPackTop), 1e-6);

        Assert.Equal(Number(expected, "chargerShelfLength"), shelf.Width);
        Assert.Equal(
            expected.GetProperty("slotCentresFromBottomLeftEnd").EnumerateArray().Select(s => s.GetDecimal()),
            bottom.Cuts.Cast<Slot>().Select(s => s.Center));
        Assert.All(bottom.Cuts.Cast<Slot>(), s => Assert.Equal((SlotEdge.VMax, 1.5m, 4m), (s.Edge, s.Width, s.Length)));
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST01_AC8_OnlyTheChargerShelfAndLipAreTurnedFrontEdgeDown(string id)
    {
        var parts = Parts(id);

        Assert.Equal(["charger-shelf", "lip"], parts.Where(p => p.Role == PartRole.Cut && p.Rotation is not null).Select(p => p.Id));
        // The gear on the shelf turns with it (Req 8); nothing else does.
        Assert.All(parts.Where(p => p.Rotation is not null), p =>
        {
            Assert.True(p.Id is "charger-shelf" or "lip" || p.Stock is "charger" or "battery-pack", p.Id);
            Assert.Equal((PartDimension.Length, 4m, 1m), (p.Rotation!.About, p.Rotation.Run, Math.Abs(p.Rotation.Rise)));
        });

        // Front edge down: the shelf turns its front toward the floor, the lip its top toward the front.
        var (shelf, lip) = (Get(parts, "charger-shelf"), Get(parts, "lip"));
        Assert.True(shelf.Rotation!.Rise < 0);
        Assert.True(lip.Rotation!.Rise > 0);
        Assert.True(lip.Min.Y < Max(shelf, Axis.Y) - shelf.Thickness * Cos);
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST01_AC9_TheCheckerPassesTheCleatsMeetOnTheBevelAndHandlesClearTheSlots(string id)
    {
        var configured = Configure(id);
        var parts = configured.Result!.Parts;
        Assert.Empty(PlanResultChecker.Check(configured.Result, configured.Reference));

        // The rack cleat's lower face and the wall cleat's upper face are one sloped plane.
        var (unit, wall) = (Get(parts, "unit-cleat"), Get(parts, "wall-cleat"));
        var (under, over) = (Assert.IsType<Bevel>(Assert.Single(unit.Cuts)), Assert.IsType<Bevel>(Assert.Single(wall.Cuts)));
        Assert.Equal((SlotEdge.VMin, LongFace.Back, SlotEdge.VMax, LongFace.Front), (under.Edge, under.LongFace, over.Edge, over.LongFace));
        Assert.Equal((unit.Min.Z, unit.Size.Z), (wall.Min.Z, wall.Size.Z));
        Assert.Equal(unit.Min.Y, Max(wall, Axis.Y) - wall.Thickness);    // at the wall face
        Assert.Equal(unit.Min.Y + unit.Thickness, Max(wall, Axis.Y));    // at the room face

        var bottom = Get(parts, "bottom");
        foreach (var tool in parts.Where(p => p.Id.StartsWith("tool-", StringComparison.Ordinal)).GroupBy(p => p.Group!))
        {
            var k = int.Parse(tool.Key.AsSpan(5), System.Globalization.CultureInfo.InvariantCulture);
            var slot = (Slot)bottom.Cuts[k];
            var (cx, front, r) = (bottom.Min.X + slot.Center, Max(bottom, Axis.Z), slot.Width / 2);
            var roundCentre = front - slot.Length + r;
            var through = tool.Where(p => p.Min.Y < Max(bottom, Axis.Y) && Max(p, Axis.Y) > bottom.Min.Y).ToList();

            Assert.NotEmpty(through);
            foreach (var part in through)
                foreach (var x in new[] { part.Min.X, Max(part, Axis.X) })
                    foreach (var z in new[] { part.Min.Z, Max(part, Axis.Z) })
                        Assert.True(
                            Math.Abs(x - cx) < r && (z >= roundCentre || (x - cx) * (x - cx) + (z - roundCentre) * (z - roundCentre) < r * r),
                            $"{part.Id} touches the bottom outside slot {k}");
        }
    }

    /// <summary>Req 6's min corners and Req 10's steps, worked out from the golden heights.</summary>
    [Fact]
    public void ST01_Req6And10_EveryCutPartSitsWhereItShouldAndIsAddedByItsStep()
    {
        var expected = Expected(Case("PW-GC-01"));
        var heights = expected.GetProperty("heights");
        var (y0, ybk, yt) = (Number(heights, "slottedBottomUnderside"), Number(heights, "chargerShelfBackBottom"), Number(heights, "topShelfUnderside"));
        var (s, w) = (Number(expected, "chargerShelfLength"), Number(expected, "overallWidth"));
        const decimal t = 0.71875m;
        var sin = Cos / 4;

        var parts = Parts("PW-GC-01");
        var sits = new Dictionary<string, (Vec3 Min, int Step)>
        {
            ["bottom"] = (new(t, y0, 2 * t), 9),
            ["top-shelf"] = (new(t, yt, 2 * t), 12),
            ["backer"] = (new(t, y0, t), 13),
            ["side-left"] = (new(0, y0, t), 9),
            ["side-right"] = (new(w - t, y0, t), 9),
            // Turned about the shelf's back bottom edge: the low corner is at the front.
            ["charger-shelf"] = (new(t, ybk - s * sin, 2 * t), 10),
            ["lip"] = (new(t, ybk + t * Cos - s * sin, 2 * t + (s - 0.75m) * Cos + t * sin), 11),
            ["unit-cleat"] = (new(0, Number(heights, "rackCleatTop") - 3.5m, 0), 14),
            ["wall-cleat"] = (new(0, Number(heights, "wallCleatBottom"), 0), 16),
            ["spacer"] = (new(0, y0, 0), 15),
        };

        static Vec3 Rounded(Vec3 v) => new(Math.Round(v.X, 9), Math.Round(v.Y, 9), Math.Round(v.Z, 9));
        Assert.Equal(sits.Count, parts.Count(p => p.Role == PartRole.Cut));
        foreach (var (id, (min, step)) in sits)
            Assert.Equal((id, Rounded(min), step), (id, Rounded(Get(parts, id).Min), Get(parts, id).Step));
        Assert.All(parts.Where(p => p.Role == PartRole.Hardware), p => Assert.Equal(16, p.Step));
        Assert.All(parts.Where(p => p.Role == PartRole.Reference), p => Assert.Equal(18, p.Step));
    }

    [Fact]
    public void ST01_AC10_EveryPartIdOfTheDefaultIsAlsoInTheEightToolRack() =>
        Assert.Empty(Parts("PW-GC-01").Select(p => p.Id).Except(Parts("PW-GC-03").Select(p => p.Id)));

    [Fact]
    public void ST01_AC11_LettersAreTheSameAtTheSmallestAndWidestAndPassTheLetterCheck()
    {
        static IEnumerable<(string, string?)> Letters(IReadOnlyList<Part> parts) =>
            parts.Where(p => p.Role == PartRole.Cut).Select(p => (p.PartNumber, p.Letter)).Distinct().Order();

        Assert.Equal(Letters(Parts("PW-GC-07")), Letters(Parts("PW-GC-06")));
        Assert.Empty(LetterCheck.Problems(new PowerWallV1(), OkIds.Select(id => Configure(id).Result!)));
    }

    [Fact]
    public void ST01_AC12_EveryPartExplodesAsRequirements6To8Say()
    {
        var cut = new Dictionary<string, Vec3>
        {
            ["bottom"] = new(0, -6, 10), ["top-shelf"] = new(0, 9, 10), ["backer"] = new(0, 0, 6), ["side-left"] = new(-9, 0, 10),
            ["side-right"] = new(9, 0, 10), ["charger-shelf"] = new(0, 3, 10), ["lip"] = new(0, 4, 13),
            ["unit-cleat"] = new(0, 3, 3), ["wall-cleat"] = new(0, 0, 0), ["spacer"] = new(0, -1, 3),
        };

        foreach (var part in Parts("PW-GC-01"))
        {
            Vec3? expected = part.Role switch
            {
                PartRole.Cut => cut[part.Id],
                PartRole.Hardware => new Vec3(0, 0, 0),
                PartRole.Context => null,
                _ => part.Stock switch
                {
                    "charger" => new Vec3(0, 3, 16),
                    "battery-pack" => new Vec3(0, 4, 16),
                    "power-strip" => new Vec3(0, 3, 18),
                    "bit-case" => new Vec3(0, 6, 18),
                    _ => new Vec3(0, 7, 16),
                },
            };
            Assert.Equal((part.Id, expected), (part.Id, part.Explode));
        }
    }

    [Fact]
    public void ST01_AC13_PanelTooLongUsesTheSheetsLengthFromTheStockSpec()
    {
        var result = Configure("PW-GC-05");

        Assert.Equal(PowerWallCodes.PanelTooLong, Assert.Single(result.Validation).Code);
        Assert.Null(result.Result);
        // The same rack fits a 10 ft sheet.
        Assert.DoesNotContain(Configure("PW-GC-05", sheetLength: 120m).Validation, m => m.Code == PowerWallCodes.PanelTooLong);
    }

    [Fact]
    public void ST01_AC14_StudsAtTwentyFourInchesAreUsedAndOneStudIsTooFew()
    {
        var result = Configure("PW-GC-09");
        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.Equal([2m, 26m], result.Result!.Parts.Where(p => p.Role == PartRole.Context).Select(p => p.Min.X + p.Size.X / 2));

        var few = Assert.Single(Configure("PW-GC-11").Validation);
        Assert.Equal(("STUDS_TOO_FEW", "firstStud"), (few.Code, few.InputKey));
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST01_AC15_OneContextStudPerStudUsedOutsideTheOverallSize(string id)
    {
        var result = Configure(id).Result!;
        var studs = result.Parts.Where(p => p.Role == PartRole.Context).ToList();

        Assert.Equal(Studs(Expected(Case(id))), studs.Select(p => p.Min.X + p.Size.X / 2));
        Assert.All(studs, s => Assert.Equal(("WS-01", null, null, Appearance.Wall), (s.PartNumber, s.Step, s.Letter, s.Appearance)));
        Assert.Equal((result with { Parts = [.. result.Parts.Except(studs)] }).Extent, result.Extent);
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST01_AC16_TheSheetsMatchTheGoldenLayout(string id)
    {
        var sheets = Expected(Case(id)).GetProperty("sheets");
        var layout = Assert.Single(Configure(id).Layout!.Sheets);

        Assert.Equal(sheets.GetProperty("count").GetInt32(), layout.Sheets.Count);
        Assert.Equal(sheets.GetProperty("cutFirst").GetString(), layout.CutFirst.ToString().ToLowerInvariant());
        Assert.Equal(
            sheets.GetProperty("layout").EnumerateArray().SelectMany((sheet, i) => sheet.EnumerateArray().SelectMany(strip =>
                strip.GetProperty("parts").EnumerateArray().Select(p => (i, Number(strip, "width"), p.GetProperty("letter").GetString(),
                    Number(p, "width"), Number(p, "length"), p.GetProperty("turned").GetBoolean())))),
            layout.Sheets.SelectMany((sheet, i) => sheet.Strips.SelectMany(strip =>
                strip.Parts.Select(p => (i, strip.Width, p.Letter, p.Width, p.Length, p.Turned)))));
    }

    [Fact]
    public void ST01_AC16_AFreeWallNarrowerThanTheRackWarnsAndStillBuilds()
    {
        var result = Configure("PW-GC-10");
        var warning = Assert.Single(result.Validation);

        Assert.Equal((ValidationSeverity.Warning, "WIDTH_EXCEEDED", "freeWall"), (warning.Severity, warning.Code, warning.InputKey));
        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
    }
}
