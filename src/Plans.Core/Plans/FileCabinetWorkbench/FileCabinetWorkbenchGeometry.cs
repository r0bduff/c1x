using Plans.Core.Inputs;
using Plans.Core.Reference;
using Keys = Plans.Core.Plans.FileCabinetWorkbench.FileCabinetWorkbenchInputs.Keys;

namespace Plans.Core.Plans.FileCabinetWorkbench;

/// <summary>
/// Every size the workbench is built from (FC-D7, FC-D10, FC-D26, FC-D43, FC-D44), used by both validation and
/// generation. Sheet and board sizes are read from the stock (FC-D4). Along the wall plywood counts as 3/4", its sold size, so
/// every cut and mark lands on an eighth and each bay is a hair roomier (FC-D59). The sides stand on a bottom as wide as the top.
/// </summary>
internal sealed class FileCabinetWorkbenchGeometry
{
    public const decimal Clearance = 0.0625m;          // c, each side of a cabinet (FC-D6)
    public const decimal HeadRoom = 0.25m;             // a, over the cabinets (FC-D6)
    public const decimal StripDepth = 4m;              // s (FC-D27)
    public const decimal ToeKick = 3m;                 // K (FC-D44)
    private const decimal MinBoxDepth = 24m;           // half a 48 in sheet
    private const decimal BoxAndTop = 2.5m;            // what the box and its top add to a cabinet's height
    private const decimal Counted = 0.75m;             // how thick the plywood counts along the wall

    public FileCabinetWorkbenchGeometry(NormalizedInputs inputs, ReferenceValues reference)
    {
        CabinetWidth = inputs.GetNumber(Keys.CabinetWidth)!.Value;
        CabinetDepth = inputs.GetNumber(Keys.CabinetDepth)!.Value;
        CabinetHeight = inputs.GetNumber(Keys.CabinetHeight)!.Value;
        Cabinets = inputs.GetCount(Keys.CabinetsPerUnit);
        Saw = inputs.GetChoice(Keys.Layout) == FileCabinetWorkbenchInputs.LayoutOptions.TwoUnitsSaw;
        BaseTop = inputs.GetNumber(Keys.CounterHeight)!.Value - CabinetHeight - BoxAndTop;
        if (Saw)
        {
            StationWidth = inputs.GetNumber(Keys.StationWidth)!.Value;
            SawDrop = inputs.GetNumber(Keys.SawDrop)!.Value;
        }

        Plywood = reference.GetStock(FileCabinetWorkbenchV2.CabinetPlywood);
        Mdf = reference.GetStock(FileCabinetWorkbenchV2.MdfStock);
        Laminate = reference.GetStock(FileCabinetWorkbenchV2.LaminateStock);
        Stud = reference.GetStock(FileCabinetWorkbenchV2.StudStock);
        Post = reference.GetStock(FileCabinetWorkbenchV2.FootStock);
        Trim = reference.GetStock(FileCabinetWorkbenchV2.TrimStock);
    }

    public StockSpec Plywood { get; }
    public StockSpec Mdf { get; }
    public StockSpec Laminate { get; }
    public StockSpec Stud { get; }
    public StockSpec Post { get; }
    public StockSpec Trim { get; }

    public decimal CabinetWidth { get; }
    public decimal CabinetDepth { get; }
    public decimal CabinetHeight { get; }
    public int Cabinets { get; }
    public bool Saw { get; }
    public decimal StationWidth { get; }               // G
    public decimal SawDrop { get; }                    // sd
    public decimal BaseTop { get; }                    // bT

    public int Units => Saw ? 2 : 1;
    public decimal P => Plywood.ActualThickness;
    public decimal Tm => Mdf.ActualThickness;
    public decimal Tl => Laminate.ActualThickness;
    public decimal RailThickness => Stud.ActualThickness;      // t2
    public decimal RailHeight => Stud.ActualWidth;             // R
    public decimal FootSize => Post.ActualWidth;               // F
    public decimal TrimThickness => Trim.ActualThickness;      // bt
    public decimal TrimWidth => Trim.ActualWidth;              // bw

    public decimal SlotWidth => CabinetWidth + 2 * Clearance;
    public decimal BoxWidth => Up16((Cabinets + 1) * Counted + Cabinets * SlotWidth);          // W
    public decimal BoxDepth => Math.Max(CabinetDepth, MinBoxDepth);                    // D
    public decimal StripLength => Math.Ceiling((CabinetHeight + HeadRoom) * 8) / 8;            // ls
    public decimal SideHeight => P + StripLength;                                              // hs

    public decimal BaseDepth => BoxDepth - ToeKick;                                      // Bd
    public decimal SideTop => BaseTop + SideHeight;                                      // sT
    public decimal MdfTopY => SideTop + P + Tm;                                          // tY
    public decimal CounterHeight => MdfTopY + Tl;                                        // H

    /// <summary>The line the cleats go under, up from the underside of the box.</summary>
    public decimal CleatLine => Math.Floor((SideHeight + P - SawDrop) * 8) / 8;
    public decimal ShelfBottom => BaseTop + CleatLine;                                   // shY
    public decimal ShelfSurface => ShelfBottom + Tm + Tl;                                // ss

    /// <summary>Clear space from one unit's box to the next: the station, never less than the two end trims.</summary>
    private decimal Gap => Math.Max(StationWidth, 2 * TrimThickness);

    public decimal UnitX(int unit) => TrimThickness + unit * (BoxWidth + Gap);           // x0
    public decimal OverallLength => Units * BoxWidth + (Units - 1) * Gap + 2 * TrimThickness;
    public decimal OverallDepth => BoxDepth + TrimThickness;
    public decimal TopLength => BoxWidth + 2 * TrimThickness;                            // Lt

    /// <summary>Past the longest laminate or trim sold, the top and front trim come in two halves (FC-D49, FC-D54).</summary>
    public bool Split => TopLength > Math.Min(Laminate.LengthsAvailable.Max(), Trim.LengthsAvailable.Max());

    /// <summary>The left half; the right one is the rest (FC-D54).</summary>
    public decimal LeftHalf => Math.Ceiling(TopLength * 4) / 8;

    /// <summary>Where strip <paramref name="k"/> (1 … n − 1) starts, from the unit's left end.</summary>
    public decimal StripOffset(int k) => k * (SlotWidth + Counted);

    /// <summary>Where cross piece <paramref name="k"/> (0 = left end, n = right end) starts, from the unit's left end.</summary>
    public decimal CrossOffset(int k) =>
        k == 0 ? 0m : k == Cabinets ? BoxWidth - RailThickness : StripOffset(k) + Counted / 2 - RailThickness / 2;

    /// <summary>Where cabinet <paramref name="j"/> (0 … n − 1) stands, from the unit's left end.</summary>
    public decimal CabinetOffset(int j) => P + j * (SlotWidth + Counted) + Clearance;

    public decimal HeightFor(decimal baseTop) => baseTop + CabinetHeight + BoxAndTop;

    // The PE-D5 grid.
    private static decimal Up16(decimal inches) => Math.Ceiling(inches * 16) / 16;

    public static decimal RoundUpForDisplay(decimal inches) => Up16(inches);
}
