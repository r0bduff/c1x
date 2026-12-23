using Plans.Core.Inputs;
using Plans.Core.Layout;
using Plans.Core.Reference;
using Keys = Plans.Core.Plans.ColdFrame.ColdFrameV1.Keys;

namespace Plans.Core.Plans.ColdFrame;

/// <summary>
/// Every size the cold frame is built from (the header of EP-Cold-Frame/decisions.md, FR-D3 to FR-D7, FR-D16), used by
/// both validation and generation. Board and panel sizes are read from the stock.
/// </summary>
internal sealed class ColdFrameGeometry
{
    public const int BedCourses = 2;
    public const int FrontCourses = 4;              // two of bed, two of frame
    public const decimal LidPitch = 48m;            // frame length per lid
    public const decimal LidGap = 0.5m;
    public const decimal RibPitch = 2.6m;
    private const double Drip = 1;                  // the lid's run past the front wall, along the slope

    public ColdFrameGeometry(NormalizedInputs inputs, ReferenceValues reference)
    {
        Lids = inputs.GetCount(Keys.Lids);
        Rise = inputs.GetCount(Keys.Rise);
        Panel = reference.GetStock($"poly-corrugated-{inputs.GetChoice(Keys.Panel)}ft");
        Board = reference.GetStock(ColdFrameV1.BoardStock);
        Square = reference.GetStock(ColdFrameV1.SquareStock);
        Beam = reference.GetStock(ColdFrameV1.BeamStock);
        Slat = reference.GetStock(ColdFrameV1.SlatStock);

        // Slope and depth solve each other; in double, then six places (the decisions' header).
        LidLength = (PanelLength - BoardLayouter.Kerf) / 2;
        var lidLength = (double)LidLength;
        var courseRise = Rise * (double)Board.ActualWidth;
        double s = 0.25, depth = 0;
        for (var i = 0; i < 60; i++)
        {
            depth = (lidLength - Drip) * Math.Cos(s);
            s = Math.Atan(courseRise / (depth - (double)Board.ActualThickness));
        }

        SlopeDegrees = Six(s * 180 / Math.PI);
        Depth = Six(depth);
        Sin = Six(Math.Sin(s));
        Cos = Six(Math.Cos(s));
        Tan = Six(Math.Tan(s));

        static decimal Six(double value) => Math.Round((decimal)value, 6);
    }

    public int Lids { get; }                        // n
    public int Rise { get; }                        // k, courses the back stands above the front
    public StockSpec Panel { get; }
    public StockSpec Board { get; }                 // 1x6
    public StockSpec Square { get; }                // 2x2
    public StockSpec Beam { get; }                  // 2x4
    public StockSpec Slat { get; }                  // 1x2

    public decimal SlopeDegrees { get; }
    public decimal Depth { get; }                   // D
    public decimal Sin { get; }
    public decimal Cos { get; }
    public decimal Tan { get; }
    public decimal LidLength { get; }               // Ls

    public decimal PanelLength => Panel.LengthsAvailable.Max();
    public decimal Course => Board.ActualWidth;     // b
    public decimal Wall => Board.ActualThickness;   // t
    public decimal Post => Square.ActualThickness;  // p

    public decimal Width => LidPitch * Lids;                                 // W
    public decimal BedTop => BedCourses * Course;                            // yBed
    public decimal FrontHeight => FrontCourses * Course;                     // yF
    public int BackCourses => FrontCourses + Rise;
    public decimal BackHeight => BackCourses * Course;                       // yB
    public decimal HingeY => SlopeY(0);                                      // H
    public decimal SideLength => Depth - Wall;
    public decimal CourseRun => SideLength / Rise;                           // dz
    public decimal LidWidth => (Width - LidGap * (Lids - 1)) / Lids;         // w
    public decimal PanelCover => 2 * Panel.ActualWidth - 2 * RibPitch;

    /// <summary>The soil to 1 in below the bed's top, to 0.1 cu ft.</summary>
    public decimal SoilCubicFeet =>
        Math.Round((Width - 2 * Wall) * (BedTop - 1) * (Depth - 2 * Wall) / 1728, 1, MidpointRounding.AwayFromZero);

    /// <summary>The slope line f(z), through the top front corner of each side.</summary>
    public decimal SlopeY(decimal z) => FrontHeight + (Depth - z) * Tan;

    /// <summary>The centre of joint <paramref name="j"/> (1 … n − 1), where two lids meet.</summary>
    public decimal JointCentre(int j) => j * LidWidth + (j - 0.5m) * LidGap;

    public decimal LidX(int lid) => (lid - 1) * (LidWidth + LidGap);

    /// <summary>Over one board length, each course is two boards, joined one board length along (FR-D3, FR-D16).</summary>
    public bool Spliced => Width > Board.LengthsAvailable.Max();
}
