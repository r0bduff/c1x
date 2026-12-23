using System.Text.Json;
using Plans.Core.Results;
using static Plans.Core.Results.PartDimension;

namespace Plans.Core.Tests.Results;

/// <summary>EP-Plan-Engine/CR-29: bevels, miters, tapers, their words, their checks and half-turn part numbers.</summary>
public class AngledCutsTests
{
    private static readonly JsonElement Cases = GoldenCases.Load("EP-Plan-Engine");

    /// <summary>Flat, length along X: u runs along the length, v across the width.</summary>
    private static readonly Orientation Flat = new(Length, Thickness, Width);

    /// <summary>Flat, length along Z: u runs across the width, v along the length.</summary>
    private static readonly Orientation Turned = new(Width, Thickness, Length);

    /// <summary>A second board goes here, clear of the first (CR-43).</summary>
    private static readonly Vec3 Beside = new(0m, 10m, 0m);

    private static Part Board(decimal thickness, decimal width, decimal length, params Cut[] cuts) => new()
    {
        Id = "strip",
        PartNumber = "A-01",
        Name = "Strip",
        Role = PartRole.Cut,
        Stock = "ply-3-4",
        Length = length,
        Width = width,
        Thickness = thickness,
        Min = new Vec3(0m, 0m, 0m),
        Orientation = Flat,
        Cuts = cuts,
        Appearance = Appearance.Sheet,
        Assemble = AssembleStyle.Grow,
        Step = 1,
    };

    private static PlanResult Result(params Part[] parts) => new()
    {
        Parts = parts,
        Hardware = [],
        Steps = [SampleResults.Step(1, [.. parts.Select(p => p.PartNumber).Distinct()], [])],
        Summary = [],
    };

    private static IReadOnlyList<ResultProblem> Check(params Part[] parts) => PlanResultChecker.Check(Result(parts));

    private static JsonElement Case(string id) =>
        Cases.GetProperty("angledCuts").EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);

    private static decimal Number(JsonElement parent, string name) => parent.GetProperty(name).GetDecimal();

    private static Part GoldenBlank(JsonElement golden, params Cut[] cuts)
    {
        var blank = golden.GetProperty("blank");
        return Board(Number(blank, "thickness"), Number(blank, "width"), Number(blank, "length"), cuts);
    }

    private static string Expected(JsonElement golden) => golden.GetProperty("expected").GetProperty("note").GetString()!;

    private static Bevel Bevel(decimal degrees, SlotEdge edge = SlotEdge.VMax, LongFace face = LongFace.Front) =>
        new(edge, Slope.FromDegrees(degrees), face);

    [Fact]
    public void CR29_AC1_AFortyFiveDegreeRipBevel_GoldenCase58()
    {
        var golden = Case("PE-GC-58");
        var cut = golden.GetProperty("cut");
        var bevel = new Bevel(
            Enum.Parse<SlotEdge>(cut.GetProperty("edge").GetString()!),
            Slope.FromDegrees(Number(cut, "degrees")),
            Enum.Parse<LongFace>(cut.GetProperty("longFace").GetString()!));
        var part = GoldenBlank(golden, bevel);
        var expected = golden.GetProperty("expected");

        Assert.Equal(Expected(golden), CutNotes.For(part));
        Assert.Equal(expected.GetProperty("angleText").GetString(), CutNotes.AngleText(bevel));
        Assert.Equal((Number(expected, "rise"), Number(expected, "run")), (bevel.Slope.Rise, bevel.Slope.Run));
        Assert.Equal(Number(golden.GetProperty("blank"), "length"), part.Size.X);
        Assert.Empty(Check(part));
    }

    [Theory]
    [InlineData(0.5, "0.5°")]
    [InlineData(7.5, "7.5°")]
    [InlineData(15, "15°")]
    [InlineData(22.5, "22.5°")]
    [InlineData(30, "30°")]
    [InlineData(45, "45°")]
    public void CR29_AC2_TheNoteReadsTheSawAngle(double degrees, string angle)
    {
        var part = Board(0.75m, 3.5m, 48m, Bevel((decimal)degrees));

        Assert.Equal($"Rip one edge at {angle}", CutNotes.For(part));
    }

    [Fact]
    public void CR29_AC3_ABevelAcrossAnEnd()
    {
        Assert.Equal("Bevel one end at 30°", CutNotes.For(Board(1.5m, 3.5m, 24m, Bevel(30m, SlotEdge.UMin))));
        Assert.Equal("Bevel both ends at 30°",
            CutNotes.For(Board(1.5m, 3.5m, 24m, Bevel(30m, SlotEdge.UMin), Bevel(30m, SlotEdge.UMax, LongFace.Back))));

        // With the length along v, the ends are the V edges and the long edges the U edges.
        Assert.Equal("Bevel one end at 30°",
            CutNotes.For(Board(1.5m, 3.5m, 24m, Bevel(30m, SlotEdge.VMin)) with { Orientation = Turned }));
        Assert.Equal("Rip both edges at 30°",
            CutNotes.For(Board(1.5m, 3.5m, 24m, Bevel(30m, SlotEdge.UMin), Bevel(30m, SlotEdge.UMax)) with { Orientation = Turned }));
    }

    [Theory]
    [InlineData(0.4, false)]
    [InlineData(0.5, true)]
    [InlineData(45, true)]
    [InlineData(45.1, false)]
    public void CR29_AC4_ABevelIsBetweenHalfADegreeAndFortyFive(double degrees, bool passes)
    {
        var problems = Check(Board(0.75m, 3.5m, 48m, Bevel((decimal)degrees)));

        if (passes)
            Assert.Empty(problems);
        else
            Assert.Contains("'strip'", Assert.Single(problems).Message);
    }

    [Fact]
    public void CR29_AC5_AtLeastAnEighthOfFaceMustRemain()
    {
        Assert.Empty(Check(Board(0.5m, 0.625m, 12m, Bevel(45m))));
        Assert.Contains("'strip'", Assert.Single(Check(Board(0.5m, 0.5625m, 12m, Bevel(45m)))).Message);
    }

    [Fact]
    public void CR29_Req3_TwoBevelsOnDifferentEdgesAtMost()
    {
        Assert.Contains("two bevels on one edge", Assert.Single(Check(Board(0.75m, 3.5m, 48m, Bevel(45m), Bevel(30m)))).Message);
        Assert.Contains("more than two", Assert.Single(Check(
            Board(0.75m, 3.5m, 48m, Bevel(45m), Bevel(45m, SlotEdge.VMin), Bevel(45m, SlotEdge.UMin)))).Message);

        // Both long points on one face: the two bevels narrow the same face, 1.5 - 2 × 0.75 = 0.
        Assert.Single(Check(Board(0.75m, 1.5m, 48m, Bevel(45m), Bevel(45m, SlotEdge.VMin))));
        // Parallel bevels narrow a face each.
        Assert.Empty(Check(Board(0.75m, 1.5m, 48m, Bevel(45m), Bevel(45m, SlotEdge.VMin, LongFace.Back))));
    }

    [Fact]
    public void CR29_Req3_AClipSharingACornerStaysInTheFaceLeftByTheBevel()
    {
        // 3 1/2 wide with 3/4 taken by the bevel leaves 2 3/4 across.
        var fits = new Clip(ClipCorner.UMaxVMax, 2m, 2.75m);
        var past = new Clip(ClipCorner.UMaxVMax, 2m, 3m);
        var otherCorner = new Clip(ClipCorner.UMaxVMin, 2m, 3m);

        Assert.Empty(Check(Board(0.75m, 3.5m, 48m, Bevel(45m), fits)));
        Assert.Contains("'strip'", Assert.Single(Check(Board(0.75m, 3.5m, 48m, Bevel(45m), past))).Message);
        Assert.Empty(Check(Board(0.75m, 3.5m, 48m, Bevel(45m), otherCorner)));
    }

    [Fact]
    public void CR29_AC6_MiterBothEnds_GoldenCase59()
    {
        var golden = Case("PE-GC-59");
        var cut = golden.GetProperty("cut");
        var slope = Slope.FromDegrees(Number(cut, "degrees"));
        var width = Number(golden.GetProperty("blank"), "width");
        Assert.True(cut.GetProperty("longPointsOnSameEdge").GetBoolean());
        var part = GoldenBlank(golden,
            Clip.EndCut(ClipCorner.UMinVMax, slope, width, Flat),
            Clip.EndCut(ClipCorner.UMaxVMax, slope, width, Flat));

        Assert.Equal(Expected(golden), CutNotes.For(part));
        Assert.Equal(Number(golden.GetProperty("expected"), "blankLength"), part.Length);
        Assert.Empty(Check(part));
    }

    [Fact]
    public void CR29_AC7_APitchPlumbCutNamesThePitch_GoldenCase60()
    {
        var golden = Case("PE-GC-60");
        var pitch = golden.GetProperty("cut").GetProperty("pitch");
        var slope = Slope.FromPitch(Number(pitch, "rise"), Number(pitch, "run"));
        var width = Number(golden.GetProperty("blank"), "width");
        var part = GoldenBlank(golden, Clip.EndCut(ClipCorner.UMaxVMax, slope, width, Flat));

        Assert.Equal(Expected(golden), CutNotes.For(part));
        Assert.Empty(Check(part));

        // The same cut on a board whose length runs along v.
        var turned = GoldenBlank(golden, Clip.EndCut(ClipCorner.UMaxVMax, slope, width, Turned)) with { Orientation = Turned };
        Assert.Equal(Expected(golden), CutNotes.For(turned));
        Assert.Empty(Check(turned));
    }

    [Fact]
    public void CR29_AC8_ARiseAndRunSlopeKeepsSizesExact()
    {
        var slope = Slope.FromRiseRun(5m, 16m);
        var clip = Clip.EndCut(ClipCorner.UMaxVMax, slope, 5.5m, Flat);
        var part = Board(0.75m, 5.5m, 48m, clip);

        Assert.Equal("17.4°", CutNotes.AngleText(part, clip));
        Assert.Equal("17.4°", CutNotes.AngleText(new Bevel(SlotEdge.VMax, slope, LongFace.Front)));
        Assert.Equal((1.71875m, 5.5m), (clip.DU, clip.DV));
        Assert.Equal(new Vec3(48m, 0.75m, 5.5m), part.Size);
    }

    [Fact]
    public void CR29_AC9_ASteepEndIsMarkedAndCut()
    {
        var part = Board(1.5m, 3.5m, 48m, Clip.EndCut(ClipCorner.UMaxVMax, Slope.FromDegrees(70m), 3.5m, Flat));

        Assert.Equal("Mark and cut one end: 9 5/8\" along, 3 1/2\" across", CutNotes.For(part));
        Assert.Empty(Check(part));

        // 60 is still on the miter saw, although its 6-place tangent is a hair over.
        var sixty = Board(1.5m, 3.5m, 48m, Clip.EndCut(ClipCorner.UMaxVMax, Slope.FromDegrees(60m), 3.5m, Flat));
        Assert.StartsWith("Miter one end at 60°", CutNotes.For(sixty));

        var over = Board(1.5m, 3.5m, 48m, Clip.EndCut(ClipCorner.UMaxVMax, Slope.FromDegrees(60.01m), 3.5m, Flat));
        Assert.StartsWith("Mark and cut one end", CutNotes.For(over));
    }

    [Fact]
    public void CR29_AC10_CleatsThatMatchAfterAHalfTurnShareANumber()
    {
        var one = Board(0.75m, 3.5m, 48m, Bevel(45m));
        var flipped = Board(0.75m, 3.5m, 48m, Bevel(45m, SlotEdge.VMin, LongFace.Back)) with { Id = "strip-2", Min = Beside };

        Assert.Empty(Check(one, flipped));

        var steeper = flipped with { Cuts = [Bevel(30m, SlotEdge.VMin, LongFace.Back)] };
        Assert.Equal(CheckRule.PartNumberIdentity, Assert.Single(Check(one, steeper)).Rule);
        // Given their own number, the matching pair is the mistake instead.
        Assert.Equal(CheckRule.PartNumberIdentity, Assert.Single(Check(one, flipped with { PartNumber = "A-02" })).Rule);
    }

    [Fact]
    public void CR29_Req7_HolesSlotsAndClipsTurnWithTheBlank()
    {
        // 48 × 3.5: u along the length, v across.
        Cut[] cuts = [new Hole(5m, 1m, 1m), new Slot(SlotEdge.UMin, 1m, 0.5m, 2m), new Clip(ClipCorner.UMaxVMax, 3m, 1m), Bevel(45m, SlotEdge.VMin)];
        // About the thickness, the length and the width axis.
        Cut[][] turns =
        [
            [new Hole(43m, 2.5m, 1m), new Slot(SlotEdge.UMax, 2.5m, 0.5m, 2m), new Clip(ClipCorner.UMinVMin, 3m, 1m), Bevel(45m, SlotEdge.VMax)],
            [new Hole(5m, 2.5m, 1m), new Slot(SlotEdge.UMin, 2.5m, 0.5m, 2m), new Clip(ClipCorner.UMaxVMin, 3m, 1m), Bevel(45m, SlotEdge.VMax, LongFace.Back)],
            [new Hole(43m, 1m, 1m), new Slot(SlotEdge.UMax, 1m, 0.5m, 2m), new Clip(ClipCorner.UMinVMax, 3m, 1m), Bevel(45m, SlotEdge.VMin, LongFace.Back)],
        ];
        var one = Board(0.75m, 3.5m, 48m, cuts);

        foreach (var turned in turns)
            Assert.Empty(Check(one, Board(0.75m, 3.5m, 48m, turned) with { Id = "strip-2", Min = Beside }));

        // Only the long face changed: no half turn does that and leaves the other cuts in place.
        Cut[] flippedBevel = [.. cuts[..3], Bevel(45m, SlotEdge.VMin, LongFace.Back)];
        Assert.Single(Check(one, Board(0.75m, 3.5m, 48m, flippedBevel) with { Id = "strip-2", Min = Beside }));
    }

    [Theory]
    [InlineData(PartDimension.Thickness)]
    [InlineData(PartDimension.Length)]
    [InlineData(PartDimension.Width)]
    public void CR29_AC11_ARotationFromAPitchIsTheSameAsOneFromRunAndRise(PartDimension about)
    {
        var fromPitch = new InPlaneRotation(Slope.FromPitch(3m, 12m), about);
        var fromRunAndRise = new InPlaneRotation(12m, 3m, about);
        var part = Board(1.5m, 3.5m, 48m);

        Assert.Equal(fromRunAndRise, fromPitch);
        Assert.Equal(
            (part with { Rotation = fromRunAndRise }).Size,
            (part with { Rotation = fromPitch }).Size);
    }

    [Fact]
    public void CR29_Req2_ATiltedRafterCanHaveBeveledEnds()
    {
        // The cold frame's rafter (EP-Cold-Frame/ST-01): turned about its width, ends beveled to stand plumb.
        var slope = Slope.FromRiseRun(1m, 4m);
        var rafter = Board(1.5m, 3.5m, 48m,
            new Bevel(SlotEdge.VMin, slope, LongFace.Front), new Bevel(SlotEdge.VMax, slope, LongFace.Back)) with
        {
            Orientation = Turned,
            Rotation = new InPlaneRotation(slope, Width),
        };

        Assert.Empty(Check(rafter));
        Assert.Equal("Bevel both ends at 14°", CutNotes.For(rafter));
    }

    [Fact]
    public void CR29_AC14_TapersAndClippedCorners_GoldenCase61()
    {
        var golden = Case("PE-GC-61");
        var cut = golden.GetProperty("cut");
        var (du, dv) = (Number(cut, "du"), Number(cut, "dv"));
        Assert.Equal("VMax", cut.GetProperty("edge").GetString());
        Part With(decimal along, decimal across) => GoldenBlank(golden, new Clip(ClipCorner.UMaxVMax, along, across));

        Assert.Equal(Expected(golden), CutNotes.For(With(du, dv)));
        Assert.Equal("Taper one edge from 5 1/2\" to a point", CutNotes.For(With(du, 5.5m)));
        Assert.Equal("Clip one corner: 12\" by 3 1/2\"", CutNotes.For(With(12m, dv)));
        Assert.Empty(Check(With(du, dv)));
    }

    [Fact]
    public void CR29_AC15_ParallelEndsAreOneSawSetting()
    {
        var slope = Slope.FromDegrees(20m);
        var part = Board(1.5m, 1.5m, 30m,
            Clip.EndCut(ClipCorner.UMinVMax, slope, 1.5m, Flat),
            Clip.EndCut(ClipCorner.UMaxVMin, slope, 1.5m, Flat));

        Assert.Equal("Miter both ends at 20°, parallel, mark 9/16\" back from the long point", CutNotes.For(part));
        Assert.Empty(Check(part));
    }

    [Fact]
    public void CR29_Req6_UnlikeEndsGetANoteEachAndSquareBoardsNone()
    {
        var part = Board(0.75m, 3.5m, 24m,
            Clip.EndCut(ClipCorner.UMinVMax, Slope.FromDegrees(45m), 3.5m, Flat),
            Clip.EndCut(ClipCorner.UMaxVMax, Slope.FromDegrees(30m), 3.5m, Flat));

        Assert.Equal(
            "Miter one end at 45°, mark 3 1/2\" back from the long point; Miter one end at 30°, mark 2\" back from the long point",
            CutNotes.For(part));
        Assert.Null(CutNotes.For(Board(0.75m, 3.5m, 24m, new Hole(5m, 1m, 1m))));
    }

    [Fact]
    public void CR29_Req1_SlopeRefusesWhatItCannotMean()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Slope.FromRiseRun(1m, 0m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Slope.FromDegrees(0.05m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Slope.FromDegrees(90m));
    }
}
