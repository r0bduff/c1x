// The namespace of the results it checks, so a test that reads results already sees it.
namespace Plans.Core.Results;

/// <summary>
/// Whether two parts' real shapes take up the same space (CR-43): the blank, cut back by its clips and
/// bevels, turned and placed, parts in their closed positions. Holes and slots are ignored, so a part
/// that sits in one counts as overlapping and its plan's test has to say so.
/// Test support, like <see cref="PlanResultChecker"/>: it works in <c>double</c> and never sizes anything.
/// </summary>
public static class PartOverlap
{
    /// <summary>Parts may touch, and sink this far (inches) into each other, before they overlap.</summary>
    private const double Tolerance = 0.001;

    public static bool Between(Part a, Part b) => Between(new Solid(a), new Solid(b));

    /// <summary>
    /// Separating axes: two convex shapes overlap only if their shadows overlap along every face
    /// normal of both and every cross product of an edge of each.
    /// </summary>
    internal static bool Between(Solid a, Solid b)
    {
        if (a.Corners.Count == 0 || b.Corners.Count == 0)
        {
            return false; // nothing left of one blank; rules 2.2 and 2.5 report why
        }

        // The world axes come first only because they rule out most pairs at once.
        IEnumerable<V> axes = [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)];
        return axes
            .Concat(a.Normals)
            .Concat(b.Normals)
            .Concat(a.Edges.SelectMany(edge => b.Edges.Select(other => V.Cross(edge, other))))
            .All(axis => axis.Length < 1e-9 || Shared(a, b, axis * (1 / axis.Length)) > Tolerance);

        static double Shared(Solid a, Solid b, V axis)
        {
            var (aMin, aMax) = a.Shadow(axis);
            var (bMin, bMax) = b.Shadow(axis);
            return Math.Min(aMax, bMax) - Math.Max(aMin, bMin);
        }
    }

    internal readonly record struct V(double X, double Y, double Z)
    {
        public double Length => Math.Sqrt(Dot(this, this));

        public static V operator +(V a, V b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        public static V operator *(V a, double by) => new(a.X * by, a.Y * by, a.Z * by);

        public static double Dot(V a, V b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static V Cross(V a, V b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        public static V Along(Axis axis, double value) => axis switch
        {
            Axis.X => new(value, 0, 0),
            Axis.Y => new(0, value, 0),
            _ => new(0, 0, value),
        };

        public double On(Axis axis) => axis == Axis.X ? X : axis == Axis.Y ? Y : Z;
    }

    /// <summary>A part as a convex solid: the box, less one half-space for each clip and bevel.</summary>
    internal sealed class Solid
    {
        public Solid(Part part)
        {
            // Built about the blank's centre, unturned: a point p is kept when n·p <= d for every face.
            var faces = new List<(V N, double D)>();
            void Keep(V n, double d) => faces.Add((n * (1 / n.Length), d / n.Length));

            foreach (var axis in Enum.GetValues<Axis>())
            {
                var half = (double)part.DimensionValue(part.Orientation.Along(axis)) / 2;
                Keep(V.Along(axis, 1), half);
                Keep(V.Along(axis, -1), half);
            }

            var (u, v, t) = (part.FaceAxes.U, part.FaceAxes.V, part.Orientation.ThicknessAxis);
            var (faceU, faceV) = ((double)part.FaceSize.U, (double)part.FaceSize.V);
            foreach (var cut in part.Cuts)
            {
                if (cut is Clip { DU: > 0, DV: > 0 } clip)
                {
                    // Kept: (distance in from the corner along u) / DU + (the same along v) / DV >= 1.
                    var towardU = clip.Corner is ClipCorner.UMinVMin or ClipCorner.UMinVMax ? 1 : -1;
                    var towardV = clip.Corner is ClipCorner.UMinVMin or ClipCorner.UMaxVMin ? 1 : -1;
                    var (du, dv) = ((double)clip.DU, (double)clip.DV);
                    Keep(V.Along(u, -towardU / du) + V.Along(v, -towardV / dv), faceU / 2 / du + faceV / 2 / dv - 1);
                }
                else if (cut is Bevel bevel)
                {
                    // Kept: the distance in from the edge covers what the tilt has taken at this depth.
                    // Front is the + side along the thickness axis, as the viewer draws it.
                    var across = bevel.Edge is SlotEdge.UMin or SlotEdge.UMax ? u : v;
                    var toward = bevel.Edge is SlotEdge.UMin or SlotEdge.VMin ? 1 : -1;
                    var tilt = (double)bevel.Slope.Rise / (double)bevel.Slope.Run;
                    Keep(
                        V.Along(across, -toward) + V.Along(t, bevel.LongFace == LongFace.Front ? -tilt : tilt),
                        (across == u ? faceU : faceV) / 2 - (double)part.Thickness / 2 * tilt);
                }
            }

            var corners = new List<V>();
            for (var i = 0; i < faces.Count; i++)
            {
                for (var j = i + 1; j < faces.Count; j++)
                {
                    for (var k = j + 1; k < faces.Count; k++)
                    {
                        var ((a, da), (b, db), (c, dc)) = (faces[i], faces[j], faces[k]);
                        var det = V.Dot(a, V.Cross(b, c));
                        if (Math.Abs(det) < 1e-9)
                        {
                            continue;
                        }

                        var point = (V.Cross(b, c) * da + V.Cross(c, a) * db + V.Cross(a, b) * dc) * (1 / det);
                        if (faces.All(face => V.Dot(face.N, point) <= face.D + 1e-7))
                        {
                            corners.Add(point);
                        }
                    }
                }
            }

            var turn = Turn(part);
            var size = part.Size;
            var centre = new V(
                (double)(part.Min.X + size.X / 2), (double)(part.Min.Y + size.Y / 2), (double)(part.Min.Z + size.Z / 2));
            Corners = [.. corners.Select(corner => turn(corner) + centre)];
            var normals = faces.Select(face => turn(face.N)).ToList();
            Normals = Directions(normals);

            // Every edge is where two faces meet; the extra directions this gives are harmless.
            Edges = Directions(normals.SelectMany((n, i) => normals.Skip(i + 1).Select(m => V.Cross(n, m))));
        }

        /// <summary>One unit vector for each line: opposite and repeated directions cast the same shadows.</summary>
        private static List<V> Directions(IEnumerable<V> vectors)
        {
            var kept = new List<V>();
            foreach (var vector in vectors.Where(v => v.Length > 1e-9))
            {
                var unit = vector * (1 / vector.Length);
                if (!kept.Any(k => V.Cross(k, unit).Length < 1e-9))
                {
                    kept.Add(unit);
                }
            }

            return kept;
        }

        public IReadOnlyList<V> Corners { get; }

        public IReadOnlyList<V> Normals { get; }

        public IReadOnlyList<V> Edges { get; }

        public (double Min, double Max) Shadow(V axis)
        {
            var (min, max) = (double.MaxValue, double.MinValue);
            foreach (var corner in Corners)
            {
                var at = V.Dot(corner, axis);
                (min, max) = (Math.Min(min, at), Math.Max(max, at));
            }

            return (min, max);
        }

        private static Func<V, V> Turn(Part part)
        {
            if (part.Rotation is not { } rotation)
            {
                return point => point;
            }

            var (u, v) = rotation.Plane(part.Orientation);
            var (cos, sin) = ((double)rotation.CosSin().Cos, (double)rotation.CosSin().Sin);

            // From u toward v, as FinishedOutline turns; the third axis stays.
            return point => point
                + V.Along(u, point.On(u) * (cos - 1) - point.On(v) * sin)
                + V.Along(v, point.On(u) * sin + point.On(v) * (cos - 1));
        }
    }
}
