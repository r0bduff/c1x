using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Keys = Plans.Core.Plans.PowerWall.PowerWallInputs.Keys;

namespace Plans.Core.Plans.PowerWall;

/// <summary>
/// Every formula in PW-D38 and PW-D41, in one place, so validation and generation never disagree. Panel and lip
/// thicknesses and the sheet's length come from the stock specs (PW-D5), except that plywood counts as 3/4", its sold size, so
/// everything a builder measures lands on an eighth (PW-D53).
/// </summary>
internal sealed class PowerWallGeometry
{
    /// <summary>The underside of the slotted bottom above the floor.</summary>
    public const decimal BottomHeight = 50m;

    public const decimal CleatWidth = 3.5m;

    /// <summary>The one strip both cleats are ripped from (PW-D45).</summary>
    public const decimal CleatStrip = 6.5m;

    public const decimal SlotWidth = 1.5m;
    public const decimal SlotDepth = 4m;

    public const decimal GearGap = 0.5m;

    /// <summary>A jigsaw's body right under its battery is 2 3/8" wide; the other tools hang by a narrower neck.</summary>
    public const decimal WideSlot = 2.5m;

    /// <summary>What a charger and a loose pack take along the shelf, with the gap after each.</summary>
    public const decimal ChargerSpace = 5.875m + GearGap, PackSpace = 3m + GearGap;

    /// <summary>A large pack standing on a charger: how high its back corner is over the shelf's underside, and how far out.</summary>
    private const decimal SeatedPackHeight = 5.85m, SeatedPackBack = 3.3m;

    private const decimal TopRise = 3m;

    /// <summary>Cut sizes and marks sit on this many to the inch.</summary>
    private const int Grid = 8;

    public PowerWallGeometry(NormalizedInputs inputs, ReferenceValues reference)
    {
        var plywood = reference.GetStock(PowerWallV2.CabinetPlywood);
        var lip = reference.GetStock(PowerWallV2.LipStock);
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
        Studs = [.. WallInputs.StudCentres(CleatLength, inputs, CleatLeft)];
        if (Studs.Count == 1)
            Studs = [Width / 2];
    }

    public StockSpec Plywood { get; }

    /// <summary>What a sheet's thickness counts as.</summary>
    public decimal T => 0.75m;

    /// <summary>The charger shelf drops about 1 in every 4 toward you (PW-D37), with both ends of its line on eighths.</summary>
    public decimal ShelfRun => ShelfDepth;
    public decimal ShelfRise => Math.Round(ShelfDepth * 2, MidpointRounding.AwayFromZero) / 8;

    public decimal SheetLength { get; }
    public decimal LipHeight { get; }
    public decimal LipThickness { get; }

    public int Slots { get; }
    public decimal Pitch { get; }
    public decimal Depth { get; }
    public decimal ToolHeight { get; }
    public decimal ChargerGap { get; }
    public int ChargersAsked { get; }

    public decimal Cos { get; }
    public decimal Sin { get; }

    /// <summary>A rack that only reaches one stud hangs centered on it (PW-D55).</summary>
    public IReadOnlyList<decimal> Studs { get; }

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

    /// <summary>As long as the backer (PW-D53), so more sizes come out of one sheet.</summary>
    public decimal CleatLength => InnerWidth;

    /// <summary>Where the cleats and spacer start along the rack.</summary>
    public decimal CleatLeft => T;

    public decimal RackCleatBottom => Top - 0.5m - CleatWidth;
    public decimal WallCleatBottom => Top - 0.5m - 2 * CleatWidth + T;

    public int Chargers => Math.Min(ChargersAsked, Math.Max(1, (int)decimal.Floor((InnerWidth - GearGap) / ChargerSpace)));
    public int SparePacks => Math.Max(0, (int)decimal.Floor((InnerWidth - GearGap - Chargers * ChargerSpace) / PackSpace));

    public bool Jigsaw => Slots > 3;

    /// <summary>A slot's width, by its place from the left.</summary>
    public decimal WidthOfSlot(int slot) => Jigsaw && slot == Slots - 1 ? WideSlot : SlotWidth;
    public IReadOnlyList<decimal> SlotCentres => [.. Enumerable.Range(0, Slots).Select(k => Pitch / 2 + k * Pitch)];

    /// <summary>Between the highest point of a seated pack, at its back end, and the top shelf (PW-D41).</summary>
    public decimal RoomOverSeatedPack =>
        TopShelfUnderside - (ChargerShelfBackBottom + SeatedPackHeight * Cos - SeatedPackBack * Sin);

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
