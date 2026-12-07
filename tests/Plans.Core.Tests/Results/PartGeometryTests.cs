using Plans.Core.Results;
using static Plans.Core.Results.PartDimension;

namespace Plans.Core.Tests.Results;

/// <summary>Orientation, world size and face axes (ST-03.AC1, AC2; CR-A AC1–AC3).</summary>
public class PartGeometryTests
{
    // Turned sizes involve a square root; the paper test (M14) compares them within 1e-20".
    private const decimal Tolerance = 1e-20m;

    private static Part Board(decimal length, decimal width, decimal thickness, Orientation orientation,
        InPlaneRotation? rotation = null) => new()
    {
        Id = "p",
        PartNumber = "P-01",
        Name = "Part",
        Role = PartRole.Cut,
        Stock = "2x4",
        Length = length,
        Width = width,
        Thickness = thickness,
        Min = new Vec3(0m, 0m, 0m),
        Orientation = orientation,
        Rotation = rotation,
        Appearance = Appearance.Lumber,
        Assemble = AssembleStyle.Grow,
        Step = 1,
    };

    // A 76 × 3 1/2 × 1 1/2 part in all six orientations: expected world size and face axes.
    public static TheoryData<PartDimension, PartDimension, PartDimension, decimal, decimal, decimal, Axis, Axis> SixOrientations => new()
    {
        { Thickness, Length, Width, 1.5m, 76m, 3.5m, Axis.Y, Axis.Z },   // the AC1 post
        { Thickness, Width, Length, 1.5m, 3.5m, 76m, Axis.Y, Axis.Z },
        { Length, Thickness, Width, 76m, 1.5m, 3.5m, Axis.X, Axis.Z },
        { Width, Thickness, Length, 3.5m, 1.5m, 76m, Axis.X, Axis.Z },
        { Length, Width, Thickness, 76m, 3.5m, 1.5m, Axis.X, Axis.Y },
        { Width, Length, Thickness, 3.5m, 76m, 1.5m, Axis.X, Axis.Y },
    };

    [Theory]
    [MemberData(nameof(SixOrientations))]
    public void ST03_AC1_SizeAndFaceAxesFollowOrientation(
        PartDimension x, PartDimension y, PartDimension z,
        decimal sizeX, decimal sizeY, decimal sizeZ, Axis u, Axis v)
    {
        var part = Board(76m, 3.5m, 1.5m, new Orientation(x, y, z));

        Assert.Equal(new Vec3(sizeX, sizeY, sizeZ), part.Size);
        Assert.Equal(new FaceAxes(u, v), part.FaceAxes);
    }

    [Theory]
    [MemberData(nameof(SixOrientations))]
    public void CRA_AC2_WithoutRotationSizeIsUnchanged(
        PartDimension x, PartDimension y, PartDimension z,
        decimal sizeX, decimal sizeY, decimal sizeZ, Axis u, Axis v)
    {
        var part = Board(76m, 3.5m, 1.5m, new Orientation(x, y, z));

        Assert.Null(part.Rotation);
        Assert.Equal(new Vec3(sizeX, sizeY, sizeZ), part.Size);
        Assert.Equal(new FaceAxes(u, v), part.FaceAxes);
    }

    [Theory]
    [InlineData(Length, Length, Thickness)]
    [InlineData(Length, Width, Width)]
    [InlineData(Thickness, Width, Thickness)]
    [InlineData(Length, Length, Length)]
    [InlineData(Length, Width, (PartDimension)7)]
    public void ST03_AC2_OrientationUsingADimensionTwiceCannotBeConstructed(PartDimension x, PartDimension y, PartDimension z)
    {
        Assert.Throws<ArgumentException>(() => new Orientation(x, y, z));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(-3)]
    public void CRA_AC1_TurnedPartSizeIsItsBoundingBox(int rise)
    {
        var part = Board(10m, 2m, 1.5m, new Orientation(Length, Width, Thickness), new InPlaneRotation(4m, rise));

        Assert.Equal(new FaceAxes(Axis.X, Axis.Y), part.FaceAxes);
        Assert.Equal(new Vec3(9.2m, 7.6m, 1.5m), part.Size);
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(4, 0)]
    [InlineData(-4, 3)]
    [InlineData(0, 0)]
    public void CRA_AC3_RunMustBePositiveAndRiseNonZero(int run, int rise)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new InPlaneRotation(run, rise));
    }

    [Fact]
    public void CRA_TurnedPartBoundingBoxInEachPlane()
    {
        // Thickness along X: turned in the Y–Z plane, u = Y, v = Z. Length on Y, width on Z.
        var aboutX = Board(10m, 2m, 1.5m, new Orientation(Thickness, Length, Width), new InPlaneRotation(4m, 3m));
        Assert.Equal(new Vec3(1.5m, 9.2m, 7.6m), aboutX.Size);

        // Thickness along Y: turned in the X–Z plane, u = X, v = Z. Width on X, length on Z.
        var aboutY = Board(10m, 2m, 1.5m, new Orientation(Width, Thickness, Length), new InPlaneRotation(4m, 3m));
        Assert.Equal(new Vec3(7.6m, 1.5m, 9.2m), aboutY.Size);
    }

    [Fact]
    public void CRA_TurnedPartBoundingBox_PaperTestBraceExample()
    {
        // Paper test §5.5: a 4-bay brace, 124 1/2 × 3 1/2 × 1 1/2, slope Run 11687.5, Rise 10200.
        // h = 15512.5 exactly; height = (124.5 × 10200 + 3.5 × 11687.5) / 15512.5 = 84 1/2 (the frame).
        var brace = Board(124.5m, 3.5m, 1.5m, new Orientation(Length, Width, Thickness), new InPlaneRotation(11687.5m, 10200m));

        var expectedX = (124.5m * 11687.5m + 3.5m * 10200m) / 15512.5m; // ≈ 96.10
        Assert.InRange(brace.Size.X, expectedX - Tolerance, expectedX + Tolerance);
        Assert.InRange(brace.Size.Y, 84.5m - Tolerance, 84.5m + Tolerance);
        Assert.Equal(1.5m, brace.Size.Z);
        Assert.Equal(96.10m, Math.Round(brace.Size.X, 2));
    }

    [Fact]
    public void CRA_OnlyTheSlopeRatioMatters()
    {
        var small = Board(10m, 2m, 1.5m, new Orientation(Length, Width, Thickness), new InPlaneRotation(4m, 3m));
        var large = small with { Rotation = new InPlaneRotation(400m, 300m) };

        Assert.Equal(small.Size, large.Size);
    }

    [Fact]
    public void ST03_PartCutsAreCopiedOnConstruction()
    {
        var cuts = new List<Cut> { new Hole(1m, 1m, 0.5m) };
        var part = Board(10m, 2m, 1.5m, new Orientation(Length, Width, Thickness)) with { Cuts = cuts };

        cuts.Add(new Hole(2m, 1m, 0.5m));

        Assert.Single(part.Cuts);
    }
}
