using Plans.Core.Results;
using static Plans.Core.Results.PartDimension;
using static Plans.Core.Tests.Results.SampleResults;

namespace Plans.Core.Tests.Results;

/// <summary>
/// CR-11: <see cref="PlanResult.Extent"/>, the true overall size of a build, measured on the
/// finished parts.
/// </summary>
public class PlanExtentTests
{
    private const decimal Tolerance = 1e-20m;

    private static void AssertVec(decimal x, decimal y, decimal z, Vec3 actual, decimal tolerance)
    {
        Assert.InRange(actual.X, x - tolerance, x + tolerance);
        Assert.InRange(actual.Y, y - tolerance, y + tolerance);
        Assert.InRange(actual.Z, z - tolerance, z + tolerance);
    }

    /// <summary>
    /// The paper test's back brace (§5.5): 124 1/2 long, across a 91 1/2 × 84 1/2 section, behind
    /// the frame. Its bounding box sticks out past the frame on both sides; its finished outline
    /// doesn't.
    /// </summary>
    private static Part PaperTestBrace()
    {
        var brace = new Part
        {
            Id = "brace-1",
            PartNumber = "X-01",
            Name = "Back brace",
            Role = PartRole.Cut,
            Stock = "2x4",
            Length = 124.5m,
            Width = 3.5m,
            Thickness = 1.5m,
            Orientation = FlatInXY,
            Rotation = new InPlaneRotation(11687.5m, 10200m),
            Min = new Vec3(0m, 0m, 0m), // replaced below from the centre
            Cuts = [new Clip(ClipCorner.UMinVMax, 3.0625m, 3.5m), new Clip(ClipCorner.UMaxVMin, 3.0625m, 3.5m)],
            Appearance = Appearance.Lumber,
            Assemble = AssembleStyle.Drop,
            Step = 1,
        };
        var size = brace.Size;
        return brace with { Min = new Vec3(45.75m - size.X / 2, 42.25m - size.Y / 2, 0.75m - size.Z / 2) };
    }

    // ---- CR-11.AC1 (stand-in until EP-Tote-Wall ST-02 builds the real plan) -----------------

    [Fact]
    public void CR11_AC1_ARackWithATurnedBackBraceMeasuresItsFinishedSize()
    {
        // The default rack's outer size is 91 1/2 × 84 1/2 × 31 1/2 (TW-GC-01): a stringer, an
        // upright and a rail reach to its edges, and the brace sits behind them.
        var brace = PaperTestBrace();
        var result = new PlanResult
        {
            Parts =
            [
                Lumber("stringer", "S-01", 91.5m, AlongX_FlatOnFloor, new Vec3(0m, 0m, 1.5m), 1),
                Lumber("upright", "U-01", 84.5m, Upright, new Vec3(0m, 0m, 1.5m), 1),
                Lumber("rail", "R-01", 30m, AlongZ_OnEdge, new Vec3(0m, 10m, 1.5m), 1),
                brace,
            ],
        };

        // The brace's bounding box alone would make the build look bigger than it is.
        Assert.True(brace.Min.X < -2m, "the brace's box should stick out past the frame");
        Assert.True(brace.Min.X + brace.Size.X > 93m);

        var extent = Assert.NotNull(result.Extent);
        AssertVec(0m, 0m, 0m, extent.Min, 0.0625m);
        AssertVec(91.5m, 84.5m, 31.5m, extent.Size, 0.0625m);
    }

    // ---- CR-11.AC2 ---------------------------------------------------------------------------

    [Fact]
    public void CR11_AC2_WithNoTurnedPartsTheExtentIsExactlyTheUnionOfTheBoxes()
    {
        // Cut and reference parts alike; a clipped part that isn't turned counts as its box.
        var clipped = Panel(cuts: [new Clip(ClipCorner.UMaxVMax, 2.25m, 5m)]);
        var parts = new[]
        {
            Lumber("stringer", "S-01", 114m, AlongX_FlatOnFloor, new Vec3(0m, 0m, 0m), 1),
            Lumber("rail", "R-01", 31.5m, AlongZ_OnEdge, new Vec3(10.25m, 3m, 0m), 1),
            clipped,
            Tote(),
        };
        var result = new PlanResult { Parts = parts };

        var low = new Vec3(parts.Min(p => p.Min.X), parts.Min(p => p.Min.Y), parts.Min(p => p.Min.Z));
        var high = new Vec3(
            parts.Max(p => p.Min.X + p.Size.X), parts.Max(p => p.Min.Y + p.Size.Y), parts.Max(p => p.Min.Z + p.Size.Z));

        var extent = Assert.NotNull(result.Extent);
        Assert.Equal(low, extent.Min);
        Assert.Equal(new Vec3(high.X - low.X, high.Y - low.Y, high.Z - low.Z), extent.Size);
        Assert.Equal(new Vec3(0m, 0m, 0m), extent.Min);
        Assert.Equal(new Vec3(120.75m, 21.25m, 31.5m), extent.Size);
    }

    [Fact]
    public void CR11_AC2_APartFarFromTheOriginMovesTheMinimumCorner()
    {
        var result = new PlanResult
        {
            Parts =
            [
                Lumber("a", "S-01", 10m, AlongX_FlatOnFloor, new Vec3(20m, 5m, -3m), 1),
                Lumber("b", "S-02", 4m, AlongX_FlatOnFloor, new Vec3(-6m, 2m, 8m), 1),
            ],
        };

        var extent = Assert.NotNull(result.Extent);
        Assert.Equal(new Vec3(-6m, 2m, -3m), extent.Min);
        Assert.Equal(new Vec3(36m, 4.5m, 14.5m), extent.Size);
        Assert.Equal(new Vec3(30m, 6.5m, 11.5m), extent.Max);
    }

    // ---- CR-11.AC3 ---------------------------------------------------------------------------

    [Fact]
    public void CR11_AC3_ATurnedClippedPartMeasuresItsFinishedOutlineNotItsBox()
    {
        // A 10 × 2 × 1 1/2 board turned 3-4-5 (cos 0.8, sin 0.6) in the X–Y plane. Its box is
        // 9.2 × 7.6 × 1.5. Clipping the top-right corner (2 along u, 1 along v) leaves the end
        // points (8, 2) and (10, 1) in the blank's frame, which turn to 1.8, 2.6 and 4, 3 above
        // the centre: the top of the outline drops from 3.8 to 3 above the centre.
        var board = Brace() with
        {
            Min = new Vec3(0m, 0m, 0m),
            Cuts = [new Clip(ClipCorner.UMaxVMax, 2m, 1m)],
        };
        Assert.Equal(new Vec3(9.2m, 7.6m, 1.5m), board.Size);

        var extent = Assert.NotNull(new PlanResult { Parts = [board] }.Extent);

        AssertVec(0m, 0m, 0m, extent.Min, Tolerance);
        AssertVec(9.2m, 6.8m, 1.5m, extent.Size, Tolerance);
        Assert.True(extent.Size.Y < board.Size.Y);
    }

    [Fact]
    public void CR11_AC3_ATurnedPartWithoutClipsIsItsOwnBox()
    {
        var board = Brace() with { Min = new Vec3(0m, 0m, 0m) };

        var extent = Assert.NotNull(new PlanResult { Parts = [board] }.Extent);

        AssertVec(0m, 0m, 0m, extent.Min, Tolerance);
        AssertVec(9.2m, 7.6m, 1.5m, extent.Size, Tolerance);
    }

    [Fact]
    public void CR11_AC3_ATurnedPartOnAnotherFacePlaneAlsoUsesItsOutline()
    {
        // The same board standing in the Y–Z plane (thickness along X): u = Y, v = Z.
        var board = Brace() with
        {
            Orientation = new Orientation(Thickness, Length, Width),
            Min = new Vec3(0m, 0m, 0m),
            Cuts = [new Clip(ClipCorner.UMaxVMax, 2m, 1m)],
        };

        var extent = Assert.NotNull(new PlanResult { Parts = [board] }.Extent);

        // Thickness along X (1.5); the finished outline 9.2 along Y and 6.8 along Z.
        AssertVec(0m, 0m, 0m, extent.Min, Tolerance);
        AssertVec(1.5m, 9.2m, 6.8m, extent.Size, Tolerance);
    }

    // ---- CR-11.AC4 (the Core half: no parts, no extent) ----------------------------------------

    [Fact]
    public void CR11_AC4_AResultWithNoPartsHasNoExtent()
    {
        Assert.Null(new PlanResult().Extent);
    }
}
