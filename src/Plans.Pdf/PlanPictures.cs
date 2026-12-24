using System.Globalization;
using System.Numerics;
using System.Text;
using Plans.Core.Results;

namespace Plans.Pdf;

/// <summary>One visible face of a part, in points from the picture's top left. A null fill shows what is behind.</summary>
internal sealed record PictureFace(string PartId, IReadOnlyList<Vector2> Points, string? Fill, string Stroke, bool Dashed);

/// <summary>A line drawing, its faces in the order they are painted (far to near).</summary>
internal sealed record Picture(float Width, float Height, IReadOnlyList<PictureFace> Faces)
{
    public string Svg()
    {
        var svg = new StringBuilder();
        svg.Append(CultureInfo.InvariantCulture,
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {Width:0.##} {Height:0.##}\" width=\"{Width:0.##}\" height=\"{Height:0.##}\">");
        foreach (var face in Faces)
        {
            svg.Append("<polygon points=\"");
            foreach (var point in face.Points)
                svg.Append(CultureInfo.InvariantCulture, $"{point.X:0.##},{point.Y:0.##} ");
            svg.Append(CultureInfo.InvariantCulture,
                $"\" fill=\"{face.Fill ?? "none"}\" stroke=\"{face.Stroke}\" stroke-width=\"{(face.Stroke == PlanPictures.Orange ? "0.9" : "0.5")}\" stroke-linejoin=\"round\"");
            if (face.Dashed)
                svg.Append(" stroke-dasharray=\"2.5 1.5\"");
            svg.Append("/>");
        }

        return svg.Append("</svg>").ToString();
    }
}

/// <summary>
/// The PDF's pictures (EP-Builds-and-Guide/ST-09), drawn from the parts: each part's solid, projected flat along the
/// view with Y up, its visible faces painted far to near. Slots and holes are left out.
/// </summary>
internal static class PlanPictures
{
    public const string Orange = "#F47A3C", DarkGrey = "#3F4043", Grey = "#85868A", LightGrey = "#C9C7C0";

    /// <summary>The boxes the pictures fit, in points: 2.5 x 2.5 in beside a step, 6 x 5 in on the cover.</summary>
    public const float StepBox = 180, CoverWidth = 432, CoverHeight = 360;

    private const float Edge = 1;   // room for the outline at the picture's border

    private sealed record Style(string Stroke, bool Dashed = false);

    /// <summary>Every part, assembled, at the plan's default view.</summary>
    public static Picture Cover(PlanResult result, Vec3 defaultView)
    {
        var view = new View(defaultView);
        var drawn = result.Parts.Select(p => (Solid: Solid.Of(p),
            Style: new Style(p.Role == PartRole.Context ? LightGrey : Grey))).ToList();
        var bounds = view.Bounds(drawn.Select(d => d.Solid));
        return view.Draw(drawn, bounds, bounds.Fit(CoverWidth, CoverHeight));
    }

    /// <summary>
    /// One picture per step. A step that draws the build shows what is there so far, at one scale for all of them;
    /// a step with a layout (CR-40) shows only its pieces, filling the box.
    /// </summary>
    public static List<Picture> Steps(PlanResult result, Vec3 defaultView)
    {
        var build = result.Parts.Where(p => p.Role != PartRole.Hardware).Select(Solid.Of).ToList();
        var steps = result.Steps.Select(step => (Step: step, View: new View(step.View ?? defaultView))).ToList();
        // The whole build sets each view's frame, so a part stays where it is from one step to the next.
        var frames = steps.Select(s => s.Step.Layout is null ? s.View.Bounds(build) : default).ToList();
        var scale = steps.Zip(frames).Where(x => x.First.Step.Layout is null)
            .Select(x => x.Second.Fit(StepBox, StepBox)).DefaultIfEmpty(1).Min();

        return [.. steps.Zip(frames, (s, frame) =>
        {
            if (s.Step.Layout is { } layout)
            {
                var pieces = layout.Select(p => (Solid: Solid.Of(p), Style: new Style(DarkGrey))).ToList();
                var bounds = s.View.Bounds(pieces.Select(p => p.Solid));
                return s.View.Draw(pieces, bounds, bounds.Fit(StepBox, StepBox));
            }

            var works = s.Step.WorksOn.ToHashSet(StringComparer.Ordinal);
            var drawn = new List<(Solid, Style)>();
            foreach (var solid in build)
            {
                var part = solid.Part;
                var style = part.Step == s.Step.Number ? new Style(Orange)
                    : works.Contains(part.Id) ? new Style(Orange, Dashed: true)
                    : part.Role == PartRole.Context ? new Style(LightGrey)
                    : part.Step is null || part.Step < s.Step.Number ? new Style(Grey)
                    : null;   // a later step's part
                if (style is not null)
                    drawn.Add((solid, style));
            }

            return s.View.Draw(drawn, frame, scale);
        })];
    }

    private readonly record struct Box(Vector2 Min, Vector2 Max)
    {
        public float Fit(float width, float height) => Math.Min(
            (width - 2 * Edge) / Math.Max(Max.X - Min.X, 0.01f),
            (height - 2 * Edge) / Math.Max(Max.Y - Min.Y, 0.01f));
    }

    /// <summary>A parallel projection from <c>toward</c> the eye, with Y up.</summary>
    private sealed class View
    {
        private readonly Vector3 _toward, _right, _up;

        public View(Vec3 toward)
        {
            _toward = Vector3.Normalize(Vector(toward));
            var right = Vector3.Cross(Vector3.UnitY, _toward);
            _right = right.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(right);   // straight down
            _up = Vector3.Cross(_toward, _right);
        }

        private Vector2 Flat(Vector3 point) => new(Vector3.Dot(point, _right), -Vector3.Dot(point, _up));

        public Box Bounds(IEnumerable<Solid> solids)
        {
            var (min, max) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
            foreach (var point in solids.SelectMany(s => s.Faces).SelectMany(f => f.Points).Select(Flat))
                (min, max) = (Vector2.Min(min, point), Vector2.Max(max, point));
            return min.X > max.X ? default : new Box(min, max);
        }

        public Picture Draw(IEnumerable<(Solid Solid, Style Style)> drawn, Box frame, float scale)
        {
            var seen = drawn
                .SelectMany(d => d.Solid.Faces
                    .Where(f => Vector3.Dot(f.Normal, _toward) > 1e-4f)
                    .Select(f => new SeenFace(d.Solid.Part, d.Style, f.Normal, f.Points, [.. f.Points.Select(Flat)],
                        f.Points.Average(p => Vector3.Dot(p, _toward)))))
                // Far to near; where two tie, the one that stands out is painted last.
                .OrderBy(f => f.Depth)
                .ThenBy(f => f.Style.Stroke == Orange)
                .ToList();
            var faces = FarToNear(seen)
                .Select(f => new PictureFace(
                    f.Part.Id,
                    [.. f.Flat.Select(p => (p - frame.Min) * scale + new Vector2(Edge))],
                    f.Part.Appearance == Appearance.Clear ? null : "#FFFFFF",
                    f.Style.Stroke,
                    f.Style.Dashed))
                .ToList();
            var size = (frame.Max - frame.Min) * scale + new Vector2(2 * Edge);
            return new Picture(size.X, size.Y, faces);
        }

        /// <summary>
        /// The same faces, each after every face it hides. The centre's depth alone paints a big face over a small one
        /// in front of it, so faces that overlap in the picture are compared where they overlap.
        /// </summary>
        private List<SeenFace> FarToNear(List<SeenFace> faces)
        {
            var behind = faces.Select(_ => new List<int>()).ToArray();
            for (var i = 0; i < faces.Count; i++)
            for (var j = i + 1; j < faces.Count; j++)
            {
                if (ReferenceEquals(faces[i].Part, faces[j].Part) || Overlap(faces[i], faces[j]) is not { } at)
                    continue;
                var nearer = DepthAt(faces[i], at) - DepthAt(faces[j], at);
                if (nearer > 0.01f)
                    behind[i].Add(j);
                else if (nearer < -0.01f)
                    behind[j].Add(i);
            }

            // shortcut: faces that hide each other in a ring keep the centre's order, split them if a plan ever shows it.
            var painted = new List<SeenFace>(faces.Count);
            var visited = new bool[faces.Count];
            void Paint(int face)
            {
                if (visited[face])
                    return;
                visited[face] = true;
                behind[face].ForEach(Paint);
                painted.Add(faces[face]);
            }

            for (var i = 0; i < faces.Count; i++)
                Paint(i);
            return painted;
        }

        /// <summary>How near the eye a face is, at a point of the picture.</summary>
        private float DepthAt(SeenFace face, Vector2 at)
        {
            var onPicture = _right * at.X - _up * at.Y;
            return Vector3.Dot(face.Normal, face.Points[0] - onPicture) / Vector3.Dot(face.Normal, _toward);
        }

        /// <summary>The middle of what two faces share in the picture; null when they only touch or miss.</summary>
        private static Vector2? Overlap(SeenFace a, SeenFace b)
        {
            if (a.Min.X >= b.Max.X || b.Min.X >= a.Max.X || a.Min.Y >= b.Max.Y || b.Min.Y >= a.Max.Y)
                return null;

            // Both are convex: cut a by each edge of b, keeping the side b's middle is on.
            var shared = a.Flat.ToList();
            var middle = b.Flat.Aggregate(Vector2.Add) / b.Flat.Length;
            for (var e = 0; e < b.Flat.Length && shared.Count > 0; e++)
            {
                var (from, to) = (b.Flat[e], b.Flat[(e + 1) % b.Flat.Length]);
                var side = MathF.Sign(Cross(to - from, middle - from));
                float Inside(Vector2 p) => side * Cross(to - from, p - from);
                var kept = new List<Vector2>();
                for (var i = 0; i < shared.Count; i++)
                {
                    var (p, q) = (shared[i], shared[(i + 1) % shared.Count]);
                    var (inP, inQ) = (Inside(p), Inside(q));
                    if (inP >= 0)
                        kept.Add(p);
                    if (inP >= 0 != inQ >= 0)
                        kept.Add(Vector2.Lerp(p, q, inP / (inP - inQ)));
                }

                shared = kept;
            }

            var area = 0f;
            for (var i = 0; i < shared.Count; i++)
                area += Cross(shared[i] - shared[0], shared[(i + 1) % shared.Count] - shared[0]) / 2;
            return MathF.Abs(area) < 0.01f ? null : shared.Aggregate(Vector2.Add) / shared.Count;   // square inches
        }

        private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
    }

    /// <summary>A face turned to the eye: in the world, and flat in the picture (inches).</summary>
    private sealed record SeenFace(Part Part, Style Style, Vector3 Normal, Vector3[] Points, Vector2[] Flat, float Depth)
    {
        public Vector2 Min { get; } = Flat.Aggregate(Vector2.Min);

        public Vector2 Max { get; } = Flat.Aggregate(Vector2.Max);
    }

    private static Vector3 Vector(Vec3 v) => new((float)v.X, (float)v.Y, (float)v.Z);

    /// <summary>A part's solid in the world: its box, less its clipped corners and bevels, turned if it is turned.</summary>
    private sealed record Solid(Part Part, List<(Vector3 Normal, Vector3[] Points)> Faces)
    {
        private const float Close = 0.001f;   // inches

        public static Solid Of(Part part)
        {
            var (u, v, w) = ((int)part.FaceAxes.U, (int)part.FaceAxes.V, (int)part.Orientation.ThicknessAxis);
            var a = (float)part.DimensionValue(part.Orientation.Along(part.FaceAxes.U));
            var b = (float)part.DimensionValue(part.Orientation.Along(part.FaceAxes.V));
            var half = (float)part.Thickness / 2;

            // The solid is convex: every point p with n·p <= k for each plane. Here p is (u, v, thickness) in the
            // blank's own frame, from its face's minimum corner and its middle thickness.
            List<(Vector3 N, float K)> planes = [];
            void Plane(float nu, float nv, float nw, float k)
            {
                var n = new Vector3(nu, nv, nw);
                planes.Add((n / n.Length(), k / n.Length()));
            }

            Plane(-1, 0, 0, 0);
            Plane(1, 0, 0, a);
            Plane(0, -1, 0, 0);
            Plane(0, 1, 0, b);
            Plane(0, 0, -1, half);
            Plane(0, 0, 1, half);
            foreach (var clip in part.Cuts.OfType<Clip>())
            {
                var atUMin = clip.Corner is ClipCorner.UMinVMin or ClipCorner.UMinVMax;
                var atVMin = clip.Corner is ClipCorner.UMinVMin or ClipCorner.UMaxVMin;
                var (nu, nv) = ((atUMin ? -1 : 1) / (float)clip.DU, (atVMin ? -1 : 1) / (float)clip.DV);
                Plane(nu, nv, 0, -1 + (atUMin ? 0 : nu * a) + (atVMin ? 0 : nv * b));
            }

            foreach (var bevel in part.Cuts.OfType<Bevel>())
            {
                // Away from the edge the short face gains thickness, run/rise for each inch.
                var back = (float)(bevel.Slope.Run / bevel.Slope.Rise);
                var (inU, inV, from) = bevel.Edge switch
                {
                    SlotEdge.UMin => (1, 0, 0f),
                    SlotEdge.UMax => (-1, 0, a),
                    SlotEdge.VMin => (0, 1, 0f),
                    _ => (0, -1, b),
                };
                Plane(-inU * back, -inV * back, bevel.LongFace == LongFace.Front ? -1 : 1, from * back - half);
            }

            var corners = new List<Vector3>();
            for (var i = 0; i < planes.Count; i++)
            for (var j = i + 1; j < planes.Count; j++)
            for (var k = j + 1; k < planes.Count; k++)
            {
                var (p, q, r) = (planes[i], planes[j], planes[k]);
                var det = Vector3.Dot(p.N, Vector3.Cross(q.N, r.N));
                if (MathF.Abs(det) < 1e-6f)
                    continue;
                var point = (p.K * Vector3.Cross(q.N, r.N) + q.K * Vector3.Cross(r.N, p.N) + r.K * Vector3.Cross(p.N, q.N)) / det;
                if (planes.All(plane => Vector3.Dot(plane.N, point) <= plane.K + Close)
                    && !corners.Any(c => Vector3.DistanceSquared(c, point) < Close * Close))
                    corners.Add(point);
            }

            // Into the world: offsets from the blank's centre, turned, then moved to where the part is.
            var centre = Vector(part.Min) + Vector(part.Size) / 2;
            var turn = part.Rotation;
            var (from1, to) = turn?.Plane(part.Orientation) ?? default;
            var (cos, sin) = turn?.CosSin() ?? (1m, 0m);
            Vector3 World(Vector3 local)
            {
                var world = new Vector3();
                world[u] = local.X;
                world[v] = local.Y;
                world[w] = local.Z;
                if (turn is null)
                    return world;
                var (x, y) = (world[(int)from1], world[(int)to]);
                world[(int)from1] = x * (float)cos - y * (float)sin;
                world[(int)to] = x * (float)sin + y * (float)cos;
                return world;
            }

            var middle = new Vector3(a / 2, b / 2, 0);
            var faces = new List<(Vector3, Vector3[])>();
            foreach (var (n, k) in planes)
            {
                var on = corners.Where(c => MathF.Abs(Vector3.Dot(n, c) - k) <= Close).ToList();
                if (on.Count < 3)
                    continue;
                var hub = on.Aggregate(Vector3.Add) / on.Count;
                var first = Vector3.Normalize(on[0] - hub);
                var second = Vector3.Cross(n, first);
                faces.Add((World(n), [.. on
                    .OrderBy(c => MathF.Atan2(Vector3.Dot(c - hub, second), Vector3.Dot(c - hub, first)))
                    .Select(c => World(c - middle) + centre)]));
            }

            return new Solid(part, faces);
        }
    }
}
