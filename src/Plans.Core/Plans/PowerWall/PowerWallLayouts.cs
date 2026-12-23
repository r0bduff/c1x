using Plans.Core.Layout;
using Plans.Core.Results;
using G = Plans.Core.Plans.PowerWall.PowerWallGeometry;

namespace Plans.Core.Plans.PowerWall;

/// <summary>
/// Steps 3 to 5 with the pieces laid flat on the floor, clear of the wall (EP-Power-Wall/CR-01). Strips and pieces come
/// from the sheet layout the captions use. A strip's width runs along X after a crosscut, along Z after a rip.
/// </summary>
internal static class PowerWallLayouts
{
    private const decimal Start = 40, Gap = 0.6m, NextSheet = 52, CleatGap = 0.8m, LipGap = 3;

    /// <summary>Step 3: each sheet's strips side by side, then its unused rest.</summary>
    public static List<Part> Strips(G g, StockSheets sheets)
    {
        var (length, span) = Spans(sheets);
        var parts = new List<Part>();
        foreach (var (sheet, k) in sheets.Sheets.Select((sheet, k) => (sheet, k)))
        {
            var across = 0m;
            foreach (var (strip, i) in sheet.Strips.Select((strip, i) => (strip, i)))
            {
                parts.Add(Lay(g, sheets, k, $"lay-strip-{k}-{i}", "LAY", "Strip", across, 0, strip.Width, length));
                across += strip.Width + Gap;
            }

            var rest = span - sheet.Strips.Sum(strip => strip.Width + BoardLayouter.Kerf);
            if (rest > 0)
                parts.Add(Offcut(g, sheets, k, $"lay-offcut-{k}", across, 0, rest, length));
        }

        return parts;
    }

    /// <summary>Step 4: the same strips cut to length, their pieces in order, then what is left of each strip.</summary>
    public static List<Part> Pieces(G g, StockSheets sheets)
    {
        var (length, _) = Spans(sheets);
        var parts = new List<Part>();
        foreach (var (sheet, k) in sheets.Sheets.Select((sheet, k) => (sheet, k)))
        {
            var across = 0m;
            foreach (var (strip, i) in sheet.Strips.Select((strip, i) => (strip, i)))
            {
                var along = 0m;
                foreach (var (piece, j) in strip.Parts.Select((piece, j) => (piece, j)))
                {
                    parts.Add(Lay(g, sheets, k, $"lay-part-{k}-{i}-{j}", piece.PartNumber, "Part", across, along,
                        piece.Width, piece.Length));
                    along += piece.Length + Gap;
                }

                var rest = length - strip.Parts.Sum(piece => piece.Length + BoardLayouter.Kerf);
                if (rest > 0)
                    parts.Add(Offcut(g, sheets, k, $"lay-waste-{k}-{i}", across, along, strip.Width, rest));
                across += strip.Width + Gap;
            }
        }

        return parts;
    }

    /// <summary>Step 5: the two cleats as they come off the saw, slopes parallel, and the lip beyond them.</summary>
    public static List<Part> Cleats(IReadOnlyList<Part> parts)
    {
        Part Find(string id) => parts.Single(p => p.Id == id);

        // Flat: the face's v runs along Z and the front face is up. One saw cut makes both slopes, so the long faces are opposite.
        Part Cleat(string id, decimal z, SlotEdge edge, LongFace longFace)
        {
            var cleat = Find(id);
            return cleat with
            {
                Min = new(0, 0, z), Orientation = PowerWallGenerator.Flat, SheetBlank = null,
                Cuts = [.. cleat.Cuts.Cast<Bevel>().Select(b => b with { Edge = edge, LongFace = longFace })],
            };
        }

        var first = Cleat("unit-cleat", Start, SlotEdge.VMax, LongFace.Front);
        var second = Cleat("wall-cleat", Start + first.Width + CleatGap, SlotEdge.VMin, LongFace.Back);
        var lip = Find("lip") with
        {
            Min = new(0, 0, second.Min.Z + second.Width + LipGap), Orientation = PowerWallGenerator.Flat, Rotation = null,
        };
        return [first, second, lip];
    }

    /// <summary>A strip's length, and the sheet's side that the strips are cut across.</summary>
    private static (decimal Length, decimal Span) Spans(StockSheets sheets) =>
        sheets.CutFirst == SheetCutDirection.Across ? (sheets.Width, sheets.Length) : (sheets.Length, sheets.Width);

    private static Part Offcut(
        G g, StockSheets sheets, int sheet, string id, decimal across, decimal along, decimal width, decimal length) =>
        Lay(g, sheets, sheet, id, "LAY", "Offcut", across, along, width, length) with { Appearance = Appearance.Wall };

    /// <summary>A flat piece, <paramref name="width"/> across its strip and <paramref name="length"/> along it.</summary>
    private static Part Lay(
        G g, StockSheets sheets, int sheet, string id, string number, string name,
        decimal across, decimal along, decimal width, decimal length)
    {
        var crosscut = sheets.CutFirst == SheetCutDirection.Across;
        var z = Start + sheet * NextSheet;
        return PowerWallGenerator.Make(id, number, name, PartRole.Context, PowerWallV1.PlywoodStock,
            crosscut ? new(across, 0, z + along) : new(along, 0, z + across),
            crosscut ? new(width, g.T, length) : new(length, g.T, width),
            crosscut
                ? new(PartDimension.Width, PartDimension.Thickness, PartDimension.Length)
                : PowerWallGenerator.Flat,
            step: null, explode: null, Appearance.Sheet);
    }
}
