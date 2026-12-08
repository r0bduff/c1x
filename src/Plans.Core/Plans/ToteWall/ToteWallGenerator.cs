using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Keys = Plans.Core.Plans.ToteWall.ToteWallInputs.Keys;

namespace Plans.Core.Plans.ToteWall;

/// <summary>
/// Turns a valid tote wall configuration into its parts, hardware, steps and summary
/// (EP-Tote-Wall/ST-02). Every size and position comes from <see cref="ToteWallGeometry"/>, the
/// same numbers validation used, so the two cannot disagree about how big the rack is.
/// </summary>
/// <remarks>
/// Formulas are TW-D1–TW-D11 and TW-D22–TW-D27; ids TW-D21; part numbers TW-D15; display hints
/// TW-D20; steps TW-D16; hardware TW-D18; summary TW-D19. Everything is in decimal inches, with
/// the origin at the back-left corner on the floor, X along the wall, Y up, Z out into the room.
/// </remarks>
internal static class ToteWallGenerator
{
    /// <summary>The saw kerf a ripped rail loses (TW-D7's <c>k</c>).</summary>
    private const decimal Kerf = 0.125m;

    private const decimal SixteenthsPerInch = 16m;

    /// <summary>Studs are assumed every 16" along the wall (TW-D4).</summary>
    private const int StudSpacing = 16;

    // The tote's visual bottom inset (TW-D20): where its base starts in from the walls of the body.
    private const decimal ToteBottomInsetX = 1m;
    private const decimal ToteBottomInsetZ = 1.25m;

    // Part numbers (TW-D15).
    private const string UprightNumber = "U-01";
    private const string StringerNumber = "S-01";
    private const string TreatedStringerNumber = "S-02";
    private const string RippedRailNumber = "R-01";
    private const string WholeRailNumber = "R-02";
    private const string ToteNumber = "B-01";

    // Steps (TW-D16): the parts belong to the step that installs them.
    private const int FramesStep = 1;
    private const int RailsStep = 2;
    private const int BraceOrWallStep = 3;
    private const int TotesStep = 4;

    // Hardware codes (TW-D18).
    private const string ThreeInchScrew = "screw-3in";
    private const string TwoAndAHalfInchScrew = "screw-2-5in";
    private const string WallScrew = "wall-screw";

    public static PlanResult Build(NormalizedInputs inputs, ReferenceValues reference)
    {
        var geometry = ToteWallGeometry.From(inputs, reference);
        var ripRails = inputs.GetBool(Keys.RipRails);

        var parts = new List<Part>();
        AddStringers(parts, geometry);
        AddUprights(parts, geometry);
        AddRails(parts, geometry, ripRails);
        AddBraces(parts, geometry);
        AddTotes(parts, geometry);

        var ordered = ShareNumbersOfIdenticalParts(parts)
            .OrderBy(p => p.Step)
            .ThenBy(p => p.Id, StringComparer.Ordinal)
            .ToList();

        return new PlanResult
        {
            Parts = ordered,
            Hardware = BuildHardware(geometry),
            Steps = BuildSteps(geometry, ripRails, ordered),
            Summary = BuildSummary(geometry, ordered, reference.GetStock(ToteWallV1.StudStock)),
        };
    }

    // ---- frames ---------------------------------------------------------------------------------

    /// <summary>Two stringers per frame, laid flat: length along X, thickness along Y, width along Z (TW-D1).</summary>
    private static void AddStringers(List<Part> parts, ToteWallGeometry g)
    {
        foreach (var (level, y) in new[] { ("bottom", 0m), ("top", g.TopStringerBottom) })
        {
            var bottom = level == "bottom";
            var treated = bottom && g.TreatedBottom;
            foreach (var (side, z) in Sides(g))
            {
                parts.Add(new Part
                {
                    Id = $"stringer-{level}-{side}",
                    PartNumber = treated ? TreatedStringerNumber : StringerNumber,
                    Name = $"{Capitalize(level)} stringer, {side}",
                    Role = PartRole.Cut,
                    Stock = treated ? ToteWallV1.TreatedStock : ToteWallV1.StudStock,
                    Length = g.OverallWidth, Width = g.Width, Thickness = g.Thickness,
                    Min = new Vec3(0m, y, z),
                    Orientation = new Orientation(PartDimension.Length, PartDimension.Thickness, PartDimension.Width),
                    Appearance = treated ? Appearance.LumberTreated : Appearance.Lumber,
                    Assemble = bottom ? AssembleStyle.SlideIn : AssembleStyle.Drop,
                    Step = FramesStep,
                });
            }
        }
    }

    /// <summary>B + 1 uprights per frame, on edge between the stringers (TW-D1, TW-D5).</summary>
    private static void AddUprights(List<Part> parts, ToteWallGeometry g)
    {
        for (var i = 0; i <= g.Bays; i++)
        {
            foreach (var (side, z) in Sides(g))
            {
                parts.Add(new Part
                {
                    Id = $"upright-{i}-{side}",
                    PartNumber = UprightNumber,
                    Name = $"Upright {i + 1}, {side}",
                    Role = PartRole.Cut,
                    Stock = ToteWallV1.StudStock,
                    Length = g.UprightLength, Width = g.Width, Thickness = g.Thickness,
                    Min = new Vec3(i * g.Pitch, g.Thickness, z),
                    Orientation = new Orientation(PartDimension.Thickness, PartDimension.Length, PartDimension.Width),
                    Appearance = Appearance.Lumber,
                    Assemble = AssembleStyle.Grow,
                    Step = FramesStep,
                });
            }
        }
    }

    /// <summary>The back frame sits at Z 0 when screwed to the wall, and 1½" out from it when free-standing (TW-D25).</summary>
    private static IEnumerable<(string Name, decimal Z)> Sides(ToteWallGeometry g)
    {
        var offset = BackOffset(g);
        yield return ("back", offset);
        yield return ("front", offset + g.FrameDepth - g.Width);
    }

    /// <summary>TW-D25's <c>zb</c>: the braces take the space behind the frames, so everything else moves out by their thickness.</summary>
    private static decimal BackOffset(ToteWallGeometry g) => g.FreeStanding ? g.Thickness : 0m;

    // ---- rails ----------------------------------------------------------------------------------

    /// <summary>
    /// Two rails per bay per row, one against the inside face of each upright, running the frames'
    /// full depth (TW-D7). Ripped, a rail hangs 1 11/16" below its top; whole, 3½" (TW-D22).
    /// </summary>
    private static void AddRails(List<Part> parts, ToteWallGeometry g, bool ripRails)
    {
        var height = ripRails ? (g.Width - Kerf) / 2 : g.Width;
        var number = ripRails ? RippedRailNumber : WholeRailNumber;
        var z = BackOffset(g);

        for (var b = 0; b < g.Bays; b++)
        {
            for (var n = 1; n <= g.Rows; n++)
            {
                var y = g.RailTops[n - 1] - height;
                foreach (var (suffix, x, name) in new[]
                {
                    ("L", g.Thickness + b * g.Pitch, "Left"),
                    ("R", (b + 1) * g.Pitch - g.Thickness, "Right"),
                })
                {
                    parts.Add(new Part
                    {
                        Id = $"rail-b{b + 1}-r{n}-{suffix}",
                        PartNumber = number,
                        Name = $"{name} rail, bay {b + 1} row {n}",
                        Role = PartRole.Cut,
                        Stock = ToteWallV1.StudStock,
                        Length = g.FrameDepth, Width = height, Thickness = g.Thickness,
                        Min = new Vec3(x, y, z),
                        Orientation = new Orientation(PartDimension.Thickness, PartDimension.Width, PartDimension.Length),
                        Appearance = Appearance.Lumber,
                        Assemble = AssembleStyle.Drop,
                        Step = RailsStep,
                    });
                }
            }
        }
    }

    // ---- back braces ----------------------------------------------------------------------------

    /// <summary>
    /// One diagonal brace per section, flat behind the back frame (Z 0 … T), rising left to right from
    /// the top of the bottom stringer to the underside of the top stringer (TW-D23, TW-D26, TW-D27).
    /// Braces with the same length and end cut share a number, numbered left to right (TW-D15).
    /// </summary>
    private static void AddBraces(List<Part> parts, ToteWallGeometry g)
    {
        var numbers = new List<(decimal Length, decimal EndCut)>();
        var height = g.UprightLength;   // Hb: from the bottom stringer's top to the top stringer's underside

        for (var s = 0; s < g.Braces.Count; s++)
        {
            var section = g.Braces[s];

            // CR-A's slope: the blank's long edge runs Run along X and Rise up Y.
            var rise = height * section.Length - section.Span * g.Width;
            var run = section.Span * section.Length + height * g.Width;
            var rotation = new InPlaneRotation(run, rise);
            var endCut = Math.Round(g.Width * rise / run * SixteenthsPerInch, MidpointRounding.AwayFromZero) / SixteenthsPerInch;

            var kind = (section.Length, endCut);
            var index = numbers.IndexOf(kind);
            if (index < 0)
            {
                numbers.Add(kind);
                index = numbers.Count - 1;
            }

            // The blank's (u 0, v 0) corner sits at (x0, T). Min is the turned blank's bounding box, whose
            // left edge is where the blank's top-left corner swings to: x0 − W·sin θ (that part is waste).
            var x0 = section.FirstUpright * g.Pitch;
            var sin = rotation.CosSin().Sin;

            parts.Add(new Part
            {
                Id = $"brace-{s + 1}",
                PartNumber = $"X-{index + 1:00}",
                Name = $"Back brace {s + 1}",
                Role = PartRole.Cut,
                Stock = ToteWallV1.StudStock,
                Length = section.Length, Width = g.Width, Thickness = g.Thickness,
                Min = new Vec3(x0 - g.Width * sin, g.Thickness, 0m),
                Orientation = new Orientation(PartDimension.Length, PartDimension.Width, PartDimension.Thickness),
                Rotation = rotation,
                Cuts =
                [
                    new Clip(ClipCorner.UMinVMax, endCut, g.Width),
                    new Clip(ClipCorner.UMaxVMin, endCut, g.Width),
                ],
                Appearance = Appearance.Lumber,
                Assemble = AssembleStyle.Drop,
                Step = BraceOrWallStep,
            });
        }
    }

    // ---- totes ----------------------------------------------------------------------------------

    /// <summary>Reference parts: a tote hangs by its lip on its two rails, centred in the bay (TW-D11).</summary>
    private static void AddTotes(List<Part> parts, ToteWallGeometry g)
    {
        var tote = g.Tote;
        var hints = new ContainerHints(tote.LipHeight, tote.RimThickness, ToteBottomInsetX, ToteBottomInsetZ);
        // TW-D31: the tote pop-up shows this name, so it's the tote's own, not the catalog row's label.
        var name = tote.Id == ToteWallGeometry.CustomToteId ? "Custom tote" : $"{tote.Brand} {tote.Model} tote";

        for (var b = 0; b < g.Bays; b++)
        {
            for (var n = 1; n <= g.Rows; n++)
            {
                parts.Add(new Part
                {
                    Id = $"tote-b{b + 1}-r{n}",
                    PartNumber = ToteNumber,
                    Name = name,
                    Role = PartRole.Reference,
                    Stock = tote.Id,
                    Length = tote.Depth, Width = tote.RimWidth, Thickness = tote.HeightWithLid,
                    Min = new Vec3(
                        g.Thickness + b * g.Pitch + (g.BayOpening - tote.RimWidth) / 2,
                        g.RailTops[n - 1] - tote.LipHeight,
                        BackOffset(g)),
                    Orientation = new Orientation(PartDimension.Width, PartDimension.Thickness, PartDimension.Length),
                    Appearance = Appearance.Container,
                    Assemble = AssembleStyle.SlideIn,
                    Step = TotesStep,
                    ContainerHints = hints,
                });
            }
        }
    }

    // ---- part numbers ---------------------------------------------------------------------------

    /// <summary>
    /// Identical cuts share one part number (PE-D7). The numbers above already do that, except when a
    /// custom tote makes two different kinds of board the same size (a whole rail as long as a
    /// stringer, say): then the later one takes the earlier one's number.
    /// </summary>
    private static List<Part> ShareNumbersOfIdenticalParts(List<Part> parts)
    {
        var firstNumber = new Dictionary<(string, PartRole, decimal, decimal, decimal, string), string>();
        var result = new List<Part>(parts.Count);

        foreach (var part in parts)
        {
            var cuts = string.Join(";", part.Cuts.Select(c => c.ToString()));
            var key = (part.Stock, part.Role, part.Length, part.Width, part.Thickness, cuts);
            var number = firstNumber.TryAdd(key, part.PartNumber) ? part.PartNumber : firstNumber[key];
            result.Add(number == part.PartNumber ? part : part with { PartNumber = number });
        }

        return result;
    }

    // ---- hardware and steps ---------------------------------------------------------------------

    /// <summary>TW-D18: simple counts a builder can check by hand.</summary>
    private static List<HardwareItem> BuildHardware(ToteWallGeometry g)
    {
        // 2 through each stringer into each end of each upright, plus 2 into each upright a brace crosses.
        var threeInch = 8 * (g.Bays + 1) + g.Braces.Sum(brace => 2 * (brace.Bays + 1));

        // 2 into each upright a rail spans, for every rail.
        var twoAndAHalfInch = 4 * (2 * g.Bays * g.Rows);

        var items = new List<HardwareItem>
        {
            new(ThreeInchScrew, "3 in construction screws", threeInch, HardwareUnit.Each),
            new(TwoAndAHalfInchScrew, "2 1/2 in construction screws", twoAndAHalfInch, HardwareUnit.Each),
        };

        if (!g.FreeStanding)
        {
            var studs = (int)Math.Floor(g.OverallWidth / StudSpacing) + 1;
            items.Add(new(WallScrew, "1/4 x 3 1/2 in structural screws", studs, HardwareUnit.Each,
                "One into each stud, assuming studs every 16 in."));
        }

        return items;
    }

    /// <summary>TW-D16's four steps; each lists the numbers of the parts it installs and the hardware it uses.</summary>
    private static List<AssemblyStep> BuildSteps(ToteWallGeometry g, bool ripRails, IReadOnlyList<Part> parts) =>
    [
        Step(FramesStep, "build-frames", "Build the back and front frames", parts, [ThreeInchScrew]),
        ripRails
            ? Step(RailsStep, "rip-and-install-rails", "Rip and install the rails", parts, [TwoAndAHalfInchScrew])
            : Step(RailsStep, "install-rails", "Install the rails", parts, [TwoAndAHalfInchScrew]),
        g.FreeStanding
            ? Step(BraceOrWallStep, "brace-back", "Brace the back", parts, [ThreeInchScrew])
            : Step(BraceOrWallStep, "attach-to-wall", "Attach the rack to the wall", parts, [WallScrew]),
        Step(TotesStep, "slide-in-totes", "Slide in the totes", parts, []),
    ];

    private static AssemblyStep Step(
        int number, string key, string title, IReadOnlyList<Part> parts, IReadOnlyList<string> hardwareCodes) => new()
    {
        Number = number,
        TitleKey = key,
        Title = title,
        PartNumbers = [.. parts.Where(p => p.Step == number).Select(p => p.PartNumber).Distinct().Order(StringComparer.Ordinal)],
        HardwareCodes = hardwareCodes,
    };

    // ---- summary --------------------------------------------------------------------------------

    /// <summary>TW-D19: the headline size and tote count, the other sizes, the board length to buy, and rail heights.</summary>
    private static List<SummaryValue> BuildSummary(ToteWallGeometry g, IReadOnlyList<Part> parts, StockSpec stud) =>
    [
        new SingleSummaryValue("overallWidth", "Wide", true, g.OverallWidth, SummaryUnit.Inches),
        new SingleSummaryValue("toteCount", "Totes", true, g.Bays * g.Rows, SummaryUnit.Count),
        new SingleSummaryValue("overallHeight", "Tall", false, g.OverallHeight, SummaryUnit.Inches),
        new SingleSummaryValue("overallDepth", "Deep", false, g.OverallDepth, SummaryUnit.Inches),
        new SingleSummaryValue("boardLength", "Boards", false, BoardLengthFeet(parts, stud), SummaryUnit.Feet),
        new TableSummaryValue(
            "railHeights", "Rail heights", false,
            ["Row", "Rail top"],
            g.RailTops.Select((top, i) => new SummaryCell[]
            {
                new NumberCell(i + 1, SummaryUnit.Count),
                new NumberCell(top, SummaryUnit.Inches),
            })),
    ];

    /// <summary>The shortest 2x4 length, in feet, that every cut part fits (braces included).</summary>
    /// <exception cref="InvalidOperationException">No board is long enough; validation and the brace split prevent this.</exception>
    private static decimal BoardLengthFeet(IReadOnlyList<Part> parts, StockSpec stud)
    {
        var longest = parts.Where(p => p.Role == PartRole.Cut).Max(p => p.Length);
        var board = stud.LengthsAvailable.Order().Cast<decimal?>().FirstOrDefault(length => length >= longest)
            ?? throw new InvalidOperationException(
                $"No {stud.Id} board is long enough for the {longest}\" part; the longest is {stud.LengthsAvailable.Max()}\".");
        return board / 12m;
    }

    private static string Capitalize(string word) => char.ToUpperInvariant(word[0]) + word[1..];
}
