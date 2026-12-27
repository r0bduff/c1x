using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Keys = Plans.Core.Plans.PowerWall.PowerWallInputs.Keys;

namespace Plans.Core.Plans.PowerWall;

/// <summary>
/// Every formula in PW-D38 and PW-D41, in one place, so validation and generation never disagree. Panel and lip
/// thicknesses and the sheet's length come from the stock specs (PW-D5).
/// </summary>
internal class PowerWallGeometry
{
    /// <summary>The underside of the slotted bottom above the floor.</summary>
    public const decimal BottomHeight = 50m;

    public const decimal CleatWidth = 3.5m;

    /// <summary>The one strip both cleats are ripped from (PW-D45).</summary>
    public const decimal CleatStrip = 6.5m;

    public const decimal SlotWidth = 1.5m;
    public const decimal SlotDepth = 4m;

    public const decimal ChargerWidth = 4m;
    public const decimal ChargerHeight = 2.25m;
    public const decimal ChargerLength = 5.5m;

    public const decimal GearGap = 0.5m;

    private const decimal TopRise = 3m;

    public PowerWallGeometry(NormalizedInputs inputs, ReferenceValues reference)
        : this(inputs, reference, PowerWallV1.PlywoodStock) =>
        Pack = inputs.GetChoice(Keys.Kit) switch
        {
            // PW-D8: length front to back, width, height.
            PowerWallInputs.KitOptions.Yellow => (4.5m, 3.0m, 2.9m),
            PowerWallInputs.KitOptions.Teal => (5.0m, 3.0m, 3.0m),
            _ => (4.8m, 3.1m, 3.0m),
        };

    protected PowerWallGeometry(NormalizedInputs inputs, ReferenceValues reference, string plywoodStock, decimal cleatLeft = 0)
    {
        var plywood = reference.GetStock(plywoodStock);
        var lip = reference.GetStock(PowerWallV1.LipStock);
        Plywood = plywood;
        SheetLength = plywood.LengthsAvailable.Max();
        LipHeight = lip.ActualWidth;
        LipThickness = lip.ActualThickness;

        Slots = inputs.GetCount(Keys.Slots);
        Pitch = inputs.GetNumber(Keys.SlotPitch)!.Value;
        Depth = inputs.GetNumber(Keys.Depth)!.Value;
        ToolHeight = inputs.GetNumber(Keys.ToolHeight)!.Value;
        ChargerGap = inputs.GetNumber(Keys.ChargerGap)!.Value;
        ChargersAsked = inputs.GetCount(Keys.Chargers);

        (Cos, Sin) = new InPlaneRotation(ShelfRun, ShelfRise).CosSin();
        CleatLeft = cleatLeft;
        Studs = [.. WallInputs.StudCentres(Width - 2 * cleatLeft, inputs, cleatLeft)];
    }

    public StockSpec Plywood { get; }

    /// <summary>What a sheet's thickness counts as.</summary>
    public virtual decimal T => Plywood.ActualThickness;

    /// <summary>Cut sizes and marks sit on this many to the inch (PW-D28).</summary>
    protected virtual int Grid => 16;

    /// <summary>The charger shelf drops 1 in every 4 toward you (PW-D37).</summary>
    public virtual decimal ShelfRun => 4m;
    public virtual decimal ShelfRise => 1m;

    public decimal SheetLength { get; }
    public decimal LipHeight { get; }
    public decimal LipThickness { get; }

    public int Slots { get; }
    public decimal Pitch { get; }
    public decimal Depth { get; }
    public decimal ToolHeight { get; }
    public decimal ChargerGap { get; }
    public int ChargersAsked { get; }
    public (decimal Length, decimal Width, decimal Height) Pack { get; }

    public decimal Cos { get; }
    public decimal Sin { get; }

    public virtual IReadOnlyList<decimal> Studs { get; }

    public decimal Width => InnerWidth + 2 * T;
    public decimal InnerWidth => Slots * Pitch;

    /// <summary>The bottom and top shelf depth.</summary>
    public decimal ShelfDepth => Down(Depth - T);

    /// <summary>Down its slope, so its front and the lip stay inside the sides.</summary>
    public decimal ChargerShelfLength => Down((Depth - T - (T + LipHeight) * Sin) / Cos);

    public decimal ChargerShelfBackBottom => BottomHeight + Up(T + ToolHeight + ChargerShelfLength * Sin);

    /// <summary>The charger shelf turns about its back bottom edge at this Z.</summary>
    public decimal ChargerShelfBackZ => 2 * T;

    public decimal TopShelfUnderside => ChargerShelfBackBottom + Up(T * Cos + ChargerGap);
    public decimal CordHoleCentre => ChargerShelfBackBottom + Up(T * Cos) + 1.75m;

    public decimal Height => Down(TopShelfUnderside - BottomHeight + T + TopRise);
    public decimal Top => BottomHeight + Height;

    public virtual decimal CleatLength => Down(Width);
    /// <summary>Where the cleats and spacer start along the rack.</summary>
    public decimal CleatLeft { get; }
    public decimal RackCleatBottom => Top - 0.5m - CleatWidth;
    public decimal WallCleatBottom => Top - 0.5m - 2 * CleatWidth + T;

    public virtual int Chargers => Math.Min(ChargersAsked, Math.Max(1, (int)decimal.Floor(InnerWidth / 7.5m)));

    public virtual int SparePacks => Math.Max(0, (int)decimal.Floor(
        (InnerWidth - ChargerWidth * Chargers - (Chargers + 1) * GearGap) / (Pack.Width + GearGap)));

    /// <summary>A slot's width, by its place from the left.</summary>
    public virtual decimal WidthOfSlot(int slot) => SlotWidth;

    /// <summary>Between the highest point of a seated pack, at its back end, and the top shelf (PW-D41).</summary>
    public virtual decimal RoomOverSeatedPack
    {
        get
        {
            var back = ChargerShelfLength - T - 0.25m - ChargerLength + 0.2m;
            var stackTop = ChargerShelfBackBottom + (T + ChargerHeight + Pack.Height) * Cos - back * Sin;
            return TopShelfUnderside - stackTop;
        }
    }

    /// <summary>
    /// The minimum corner, after the shelf's turn, of a box that lies at <paramref name="flat"/> with
    /// <paramref name="size"/> before it (CR-36).
    /// </summary>
    public Vec3 Turned(Vec3 flat, Vec3 size)
    {
        var (y, z) = (flat.Y - ChargerShelfBackBottom, flat.Z - ChargerShelfBackZ);
        return new(flat.X,
            ChargerShelfBackBottom + y * Cos - (z + size.Z) * Sin,
            ChargerShelfBackZ + z * Cos + y * Sin);
    }

    private decimal Down(decimal inches) => decimal.Floor(inches * Grid) / Grid;

    private decimal Up(decimal inches) => decimal.Ceiling(inches * Grid) / Grid;
}
