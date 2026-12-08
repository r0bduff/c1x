using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Units;
using Keys = Plans.Core.Plans.ToteWall.ToteWallInputs.Keys;
using MountingOptions = Plans.Core.Plans.ToteWall.ToteWallInputs.MountingOptions;

namespace Plans.Core.Plans.ToteWall;

/// <summary>
/// One diagonal back brace (TW-D23, TW-D24, TW-D26): which uprights it spans, and how long the
/// board is that makes it. Free-standing racks only.
/// </summary>
/// <param name="FirstUpright">The upright (0-based) at the section's left end.</param>
/// <param name="Bays">How many bays the brace spans; it crosses <c>Bays + 1</c> uprights.</param>
/// <param name="Span">Outer face to outer face of the section's end uprights (TW-D26's <c>A</c>).</param>
/// <param name="Length">The blank, long point to long point, rounded down to 1/16" (TW-D26's <c>Lb</c>).</param>
public sealed record BraceSection(int FirstUpright, int Bays, decimal Span, decimal Length);

/// <summary>
/// Every size the tote wall depends on, worked out once from the inputs and reference data
/// (EP-Tote-Wall/ST-01 Req 7). Validation uses it now, and the generator (ST-02) uses the same
/// numbers to place parts, so the two can never disagree about how big the rack is.
/// </summary>
/// <remarks>
/// Formulas are TW-D2, TW-D6, TW-D9, TW-D10 and TW-D24–TW-D26, in decimal inches. The values
/// that need the stock lengths or a square root are worked out only when first asked for, so
/// validation can measure a rack that is too wide to build (and so has no sensible braces).
/// </remarks>
public sealed class ToteWallGeometry
{
    /// <summary>Space between the tote's rim and each upright, one side (TW-D6).</summary>
    public const decimal RimClearance = 0.375m;

    /// <summary>A brace never spans more than this many bays (TW-D24).</summary>
    public const int MaxBraceBays = 4;

    /// <summary>The id a custom tote is given, matching the reserved catalog value.</summary>
    public const string CustomToteId = CatalogRefInput.Custom;

    /// <summary>A custom tote's rim thickness: shown in the viewer only, never used for fit (TW-D13).</summary>
    private const decimal CustomRimThickness = 1.25m;

    private const decimal SixteenthsPerInch = 16m;

    private readonly StockSpec _stud;
    private readonly Lazy<IReadOnlyList<BraceSection>> _braces;

    private ToteWallGeometry(NormalizedInputs inputs, ReferenceValues reference)
    {
        _stud = reference.GetStock(ToteWallV1.StudStock);
        Thickness = _stud.ActualThickness;
        Width = _stud.ActualWidth;

        Bays = inputs.GetCount(Keys.Bays);
        Rows = inputs.GetCount(Keys.Rows);
        Gap = inputs.GetNumber(Keys.Gap)!.Value;
        TreatedBottom = inputs.GetBool(Keys.TreatedBottom);
        FreeStanding = inputs.GetChoice(Keys.Mounting) == MountingOptions.FreeStanding;
        Tote = ResolveTote(inputs, reference);

        // TW-D6: the rim keeps clear of each upright, so the opening is the rim plus play each side.
        BayOpening = Tote.RimWidth + 2 * RimClearance;
        Pitch = Thickness + BayOpening;

        // TW-D10, TW-D2, TW-D25
        OverallWidth = (Bays + 1) * Thickness + Bays * BayOpening;
        FrameDepth = Tote.Depth;
        OverallDepth = FreeStanding ? FrameDepth + Thickness : FrameDepth;

        // TW-D9
        RailTops = [.. Enumerable.Range(1, Rows).Select(n =>
            Thickness + Gap + Tote.LipHeight + (n - 1) * (Tote.HeightWithLid + Gap))];
        TopStringerBottom = RailTops[^1] + (Tote.HeightWithLid - Tote.LipHeight) + Gap;
        UprightLength = TopStringerBottom - Thickness;
        OverallHeight = TopStringerBottom + Thickness;

        var stringerStocks = TreatedBottom
            ? new[] { _stud, reference.GetStock(ToteWallV1.TreatedStock) }
            : [_stud];
        LongestStringerBoard = stringerStocks.Min(LongestLength);

        _braces = new(() => FreeStanding ? WorkOutBraces() : Array.Empty<BraceSection>());
    }

    /// <summary>Works out the geometry for inputs that have already passed the tote check.</summary>
    /// <exception cref="InvalidOperationException">The reference data lacks a stock the plan declares.</exception>
    public static ToteWallGeometry From(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);
        return new ToteWallGeometry(inputs, reference);
    }

    /// <summary>
    /// The tote the rack is built around (EP-Tote-Wall/ST-01 Req 5): the catalog's spec, or one
    /// built from the four custom measurements.
    /// </summary>
    public static ToteSpec ResolveTote(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        if (inputs.GetCatalogRef(Keys.Tote) != CustomToteId)
            return reference.GetTote(Keys.Tote);

        return new ToteSpec
        {
            Id = CustomToteId, DisplayName = "Custom tote", Brand = "Custom", Model = "Custom", Store = "",
            NominalGallons = 0,
            RimWidth = inputs.GetNumber(Keys.CustomRimWidth)!.Value,
            Depth = inputs.GetNumber(Keys.CustomDepth)!.Value,
            HeightWithLid = inputs.GetNumber(Keys.CustomHeight)!.Value,
            LipHeight = inputs.GetNumber(Keys.CustomLipHeight)!.Value,
            RimThickness = CustomRimThickness,
            Verified = false,
        };
    }

    public int Bays { get; }

    public int Rows { get; }

    /// <summary>The one even gap (TW-D8).</summary>
    public decimal Gap { get; }

    public bool TreatedBottom { get; }

    /// <summary>True when the rack stands on its own with a back brace; false when screwed to the wall.</summary>
    public bool FreeStanding { get; }

    public ToteSpec Tote { get; }

    /// <summary>The 2x4's actual thickness (1.5), <c>T</c> in the design.</summary>
    public decimal Thickness { get; }

    /// <summary>The 2x4's actual width (3.5), <c>W</c> in the design.</summary>
    public decimal Width { get; }

    /// <summary>Clear width of one bay, upright to upright (TW-D6's <c>o</c>).</summary>
    public decimal BayOpening { get; }

    /// <summary>Upright to the next upright, start to start (TW-D5).</summary>
    public decimal Pitch { get; }

    public decimal OverallWidth { get; }

    public decimal OverallHeight { get; }

    /// <summary>The frames' depth: the tote's depth (TW-D2). The base the tip-over check measures.</summary>
    public decimal FrameDepth { get; }

    /// <summary>Floor depth: the frames, plus the brace's thickness when free-standing (TW-D25).</summary>
    public decimal OverallDepth { get; }

    /// <summary>The top of each row's rails, bottom row first (TW-D9).</summary>
    public IReadOnlyList<decimal> RailTops { get; }

    /// <summary>Where the top stringer's underside sits (TW-D9's <c>S</c>).</summary>
    public decimal TopStringerBottom { get; }

    /// <summary>Each upright's length: between the bottom and top stringers.</summary>
    public decimal UprightLength { get; }

    /// <summary>
    /// The longest board every stringer's stock comes in: the shorter of the 2x4 and, when the
    /// bottom stringers are treated, the treated 2x4 (TW-D14).
    /// </summary>
    public decimal LongestStringerBoard { get; }

    /// <summary>The top row's rail top: what the reach check measures (TW-D14).</summary>
    public decimal TopRailTop => RailTops[^1];

    /// <summary>
    /// The back braces, left to right; empty when wall-mounted (TW-D24). Never an error: the
    /// rack splits the brace into more sections until each fits on boards it already needs.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Even single-bay braces don't fit the longest board, or a part is longer than any board.
    /// Neither can happen within the input ranges, so this is a programming error, not a user message.
    /// </exception>
    public IReadOnlyList<BraceSection> Braces => _braces.Value;

    /// <summary>
    /// TW-D24: for each 2x4 length from the shortest the rest of the rack needs, try the fewest
    /// sections that keep each brace at 4 bays or fewer, then one more, and so on up to one per
    /// bay; the first split whose every brace fits that length wins.
    /// </summary>
    private IReadOnlyList<BraceSection> WorkOutBraces()
    {
        var needed = Math.Max(Math.Max(UprightLength, OverallWidth), FrameDepth);
        var lengths = _stud.LengthsAvailable.Order().ToList();
        var start = lengths.FindIndex(length => length >= needed);
        if (start < 0)
            throw new InvalidOperationException(
                $"No {_stud.Id} board is long enough for the {needed}\" part the tote wall needs; the longest is {lengths.LastOrDefault()}\".");

        foreach (var board in lengths.Skip(start))
            for (var count = (Bays + MaxBraceBays - 1) / MaxBraceBays; count <= Bays; count++)
            {
                var sections = Split(count);
                if (sections.All(section => section.Length <= board))
                    return sections;
            }

        throw new InvalidOperationException(
            $"A brace for even one bay doesn't fit the longest {_stud.Id} board ({lengths[^1]}\"): the stock data or input ranges changed.");
    }

    /// <summary>The bays shared out as evenly as possible, larger sections first (5 → 3 + 2).</summary>
    private List<BraceSection> Split(int count)
    {
        var sections = new List<BraceSection>(count);
        var first = 0;
        for (var i = 0; i < count; i++)
        {
            var bays = Bays / count + (i < Bays % count ? 1 : 0);
            sections.Add(BraceFor(first, bays));
            first += bays;
        }

        return sections;
    }

    /// <summary>
    /// TW-D26: <c>Lb = √(A² + Hb² − W²)</c> rounded down to 1/16", where <c>A</c> is the section's
    /// width, <c>Hb</c> the upright length and <c>W</c> the board's width.
    /// </summary>
    private BraceSection BraceFor(int firstUpright, int bays)
    {
        var span = bays * Pitch + Thickness;
        var diagonal = DecimalMath.Sqrt(span * span + UprightLength * UprightLength - Width * Width);
        return new BraceSection(firstUpright, bays, span, Math.Floor(diagonal * SixteenthsPerInch) / SixteenthsPerInch);
    }

    private static decimal LongestLength(StockSpec stock) =>
        stock.LengthsAvailable.Count > 0
            ? stock.LengthsAvailable.Max()
            : throw new InvalidOperationException($"Stock \"{stock.Id}\" has no lengths available.");
}
