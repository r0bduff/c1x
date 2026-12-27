using Plans.Core.Results;

namespace Plans.Core.Engine;

/// <summary>What the plans that describe their steps' pictures (PE-D40) draw them with.</summary>
internal static class Pictures
{
    /// <summary>A line the builder draws, cuts or screws along.</summary>
    public static PictureMark Pencil(Vec3 from, Vec3 to, string text = "") => new(from, to, text, Measure: false);

    /// <summary>Words on a flat drawing, centred on a point.</summary>
    public static PictureMark Words(decimal x, decimal y, string text) => Pencil(new(x, y, 1), new(x, y, 1), text);

    public static PlanExtent Room(decimal left, decimal right, decimal low, decimal high, decimal back, decimal front) =>
        new(new(left, low, back), new(right - left, high - low, front - back));

    /// <summary>A camera direction from how far round it is to the right and how far up, in radians.</summary>
    public static Vec3 Look(double round, double up) => new(
        Math.Round((decimal)(Math.Sin(round) * Math.Cos(up)), 3), Math.Round((decimal)Math.Sin(up), 3), Math.Round((decimal)(Math.Cos(round) * Math.Cos(up)), 3));

    /// <summary>A piece drawn for one step only; its longest side is its length.</summary>
    public static Part Prop(string id, string name, Vec3 min, Vec3 size, Appearance look)
    {
        var by = Enum.GetValues<Axis>().OrderByDescending(size.Along).ToArray();
        PartDimension On(Axis axis) => axis == by[0] ? PartDimension.Length : axis == by[1] ? PartDimension.Width : PartDimension.Thickness;
        return new()
        {
            Id = id, PartNumber = "X-92", Name = name, Role = PartRole.Reference, Stock = Drawn,
            Length = size.Along(by[0]), Width = size.Along(by[1]), Thickness = size.Along(by[2]), Min = min,
            Orientation = new(On(Axis.X), On(Axis.Y), On(Axis.Z)), Appearance = look, Assemble = AssembleStyle.Drop, Step = null,
        };
    }

    /// <summary>The stock of a piece that is only drawn: the step's words don't list it.</summary>
    public const string Drawn = "drawn-only";

    /// <summary>A pencil on a flat drawing, its point at <paramref name="tip"/>, leaning up and to the right.</summary>
    public static IEnumerable<Part> PencilAt(string id, Vec3 tip)
    {
        var from = 0m;
        foreach (var (long_, wide, look) in new[]
        {
            (0.2m, 0.1m, Appearance.ReferenceBody), (0.25m, 0.18m, Appearance.BrightMetal), (0.25m, 0.31m, Appearance.BrightMetal),
            (0.25m, 0.44m, Appearance.BrightMetal), (5.6m, 0.54m, Appearance.ReferenceAccent),
        })
        {
            var middle = (from + long_ / 2) * 0.7071m;
            Part piece = new()
            {
                Id = $"{id}-{from:0.##}", PartNumber = "X-92", Name = "Pencil", Role = PartRole.Reference, Stock = Drawn,
                Length = long_, Width = wide, Thickness = wide, Min = default,
                Orientation = new(PartDimension.Width, PartDimension.Length, PartDimension.Thickness), Rotation = new(1, -1),
                Shape = PartShape.Cylinder, Appearance = look, Assemble = AssembleStyle.Drop, Step = null,
            };
            // Turned, it takes more room than its own size.
            yield return piece with { Min = new(tip.X + middle - piece.Size.X / 2, tip.Y + middle - piece.Size.Y / 2, tip.Z) };
            from += long_;
        }
    }
}
