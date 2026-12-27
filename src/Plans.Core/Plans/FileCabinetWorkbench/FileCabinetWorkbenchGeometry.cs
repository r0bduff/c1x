using Plans.Core.Inputs;
using Plans.Core.Reference;
using Keys = Plans.Core.Plans.FileCabinetWorkbench.FileCabinetWorkbenchInputs.Keys;

namespace Plans.Core.Plans.FileCabinetWorkbench;

/// <summary>
/// Every size the workbench is built from (FC-D7, FC-D10, FC-D26, FC-D43, FC-D44), used by both validation and
/// generation. Sheet and board sizes are read from the stock (FC-D4). Positions and thicknesses are never rounded.
/// </summary>
internal class FileCabinetWorkbenchGeometry
{
    public const decimal Clearance = 0.0625m;          // c, each side of a cabinet (FC-D6)
    public const decimal HeadRoom = 0.25m;             // a, over the cabinets (FC-D6)
    public const decimal StripDepth = 4m;              // s (FC-D27)
    public const decimal ToeKick = 3m;                 // K (FC-D44)
    public const decimal MinBoxDepth = 23.9375m;       // half a 48 in sheet less a kerf (FC-D43)

    public FileCabinetWorkbenchGeometry(NormalizedInputs inputs, ReferenceValues reference)
        : this(inputs, reference, FileCabinetWorkbenchV1.PlywoodStock, inputs.GetNumber(Keys.BaseHeight)!.Value)
    {
    }

    protected FileCabinetWorkbenchGeometry(NormalizedInputs inputs, ReferenceValues reference, string plywood, decimal baseTop)
    {
        CabinetWidth = inputs.GetNumber(Keys.CabinetWidth)!.Value;
        CabinetDepth = inputs.GetNumber(Keys.CabinetDepth)!.Value;
        CabinetHeight = inputs.GetNumber(Keys.CabinetHeight)!.Value;
        Cabinets = inputs.GetCount(Keys.CabinetsPerUnit);
        Saw = inputs.GetChoice(Keys.Layout) == FileCabinetWorkbenchInputs.LayoutOptions.TwoUnitsSaw;
        BaseTop = baseTop;
        if (Saw)
        {
            StationWidth = inputs.GetNumber(Keys.StationWidth)!.Value;
            SawDrop = inputs.GetNumber(Keys.SawDrop)!.Value;
        }

        Plywood = reference.GetStock(plywood);
        Mdf = reference.GetStock(FileCabinetWorkbenchV1.MdfStock);
        Laminate = reference.GetStock(FileCabinetWorkbenchV1.LaminateStock);
        Stud = reference.GetStock(FileCabinetWorkbenchV1.StudStock);
        Post = reference.GetStock(FileCabinetWorkbenchV1.FootStock);
        Trim = reference.GetStock(FileCabinetWorkbenchV1.TrimStock);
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

    /// <summary>How thick the plywood counts when a box is laid out along the wall.</summary>
    protected virtual decimal Counted => P;

    public decimal SlotWidth => CabinetWidth + 2 * Clearance;
    public decimal BoxWidth => Up16((Cabinets + 1) * Counted + Cabinets * SlotWidth);          // W
    public virtual decimal BoxDepth => Math.Max(CabinetDepth, MinBoxDepth);                    // D
    public virtual decimal SideHeight => Up16(P + CabinetHeight + HeadRoom);                   // hs
    public virtual decimal StripLength => Down16(SideHeight - P);                        // ls

    /// <summary>How far above the base the sides start, and how far in from the box's ends the bottom does: hung outside it.</summary>
    public virtual decimal SideStart => 0m;
    public virtual decimal BottomInset => P;
    public decimal BaseDepth => BoxDepth - ToeKick;                                      // Bd
    public decimal SideTop => BaseTop + SideHeight;                                      // sT
    public decimal MdfTopY => SideTop + P + Tm;                                          // tY
    public decimal CounterHeight => MdfTopY + Tl;                                        // H

    public virtual decimal ShelfBottom => BaseTop + Down16(SideHeight + P - SawDrop);            // shY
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
    public virtual decimal LeftHalf => Up16(TopLength / 2);

    /// <summary>Where strip <paramref name="k"/> (1 … n − 1) starts, from the unit's left end.</summary>
    public decimal StripOffset(int k) => k * (SlotWidth + Counted);

    /// <summary>Where cross piece <paramref name="k"/> (0 = left end, n = right end) starts, from the unit's left end.</summary>
    public decimal CrossOffset(int k) =>
        k == 0 ? 0m : k == Cabinets ? BoxWidth - RailThickness : StripOffset(k) + Counted / 2 - RailThickness / 2;

    /// <summary>Where cabinet <paramref name="j"/> (0 … n − 1) stands, from the unit's left end.</summary>
    public decimal CabinetOffset(int j) => P + j * (SlotWidth + Counted) + Clearance;

    // The PE-D5 grid.
    private static decimal Up16(decimal inches) => Math.Ceiling(inches * 16) / 16;

    private static decimal Down16(decimal inches) => Math.Floor(inches * 16) / 16;

    public static decimal RoundUpForDisplay(decimal inches) => Up16(inches);
}
