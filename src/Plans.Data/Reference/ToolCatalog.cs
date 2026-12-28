using System.Collections.Frozen;
using System.Text.Json;
using System.Text.RegularExpressions;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Data.Reference;

/// <summary>Loads and validates the tool files once, keeping both their specs and their original JSON.</summary>
public sealed class ToolCatalog
{
    private const decimal FootprintTolerance = 0.001m;
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };
    private static readonly Regex ToolId = new(@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z", RegexOptions.CultureInvariant);
    private static readonly Regex Color = new(@"\A#[0-9a-fA-F]{6}\z", RegexOptions.CultureInvariant);
    private static readonly Regex ModelFile = new(@"\A/models/[a-z0-9-]+\.glb\z", RegexOptions.CultureInvariant);
    private readonly Dictionary<string, Entry> _tools = new(StringComparer.Ordinal);

    public ToolCatalog(string directory)
    {
        foreach (var path in Directory.EnumerateFiles(directory, "*.json").Order(StringComparer.Ordinal))
        {
            try
            {
                var bytes = File.ReadAllBytes(path);
                var file = JsonSerializer.Deserialize<ToolFile>(bytes, Json)
                    ?? throw new InvalidDataException("The tool file must contain an object.");
                Validate(file);

                var points = (file.Points ?? []).ToFrozenDictionary(
                    p => p.Key, p => new Vec3(p.Value[0], p.Value[1], p.Value[2]), StringComparer.Ordinal);
                var spec = new ToolSpec(file.Id, file.Version, file.Name, file.Footprint, points);
                if (!_tools.TryAdd(file.Id, new Entry(spec, bytes)))
                    throw new InvalidDataException($"Duplicate tool id '{file.Id}'.");
            }
            catch (Exception error) when (error is IOException or InvalidDataException or JsonException or OverflowException)
            {
                throw new InvalidDataException($"Tool file '{path}': {error.Message}", error);
            }
        }
    }

    public Entry? Find(string id) => _tools.GetValueOrDefault(id);

    public sealed class Entry(ToolSpec spec, byte[] json)
    {
        public ToolSpec Spec { get; } = spec;
        public Stream OpenJson() => new MemoryStream(json, writable: false);
    }

    private static void Validate(ToolFile tool)
    {
        Require(ToolId.IsMatch(tool.Id), "Tool id must be lowercase kebab case.");
        Require(tool.Version >= 0, "Tool version must be a whole number.");
        Require(!string.IsNullOrWhiteSpace(tool.Name), "Tool name must be present.");
        var bounds = new[] { tool.Footprint.Width, tool.Footprint.Height, tool.Footprint.Depth };
        Require(bounds.All(dimension => dimension > 0), "Footprint dimensions must be positive.");
        Require(tool.Model is null ? tool.Pieces.Length > 0 : ModelFile.IsMatch(tool.Model), "A tool needs pieces, or a model at /models/<name>.glb.");
        Require(tool.Turn is null || tool is { Turn.Length: 3, Model: not null }, "Only a model can be turned, by [x, y, z] degrees.");
        if (tool.Points is not null)
            foreach (var (name, point) in tool.Points)
                Require(!string.IsNullOrWhiteSpace(name) && point is { Length: 3 },
                    $"Named point '{name}' must give [x, y, z].");

        foreach (var piece in tool.Pieces)
        {
            if (piece is null)
                throw new InvalidDataException("A piece must be an object.");

            void Check(bool condition, string rule) => Require(condition, $"Piece '{piece.Id}': {rule}");

            Check(!string.IsNullOrWhiteSpace(piece.Id), "Id must be present.");
            Check(piece.Min.Length == 3 && piece.Size.Length == 3 && piece.Size.All(size => size > 0),
                "Min and size must give [x, y, z], with positive sizes.");
            Check(Color.IsMatch(piece.Color), "Color must be #RRGGBB.");
            Check(Enumerable.Range(0, 3).All(axis =>
                    piece.Min[axis] >= -FootprintTolerance
                    && piece.Min[axis] + piece.Size[axis] <= bounds[axis] + FootprintTolerance),
                "Piece is outside the footprint.");

            switch (piece.Shape)
            {
                case "box":
                    break;
                case "rounded":
                    Check(piece.Radius is > 0 && piece.Radius <= piece.Size.Min() / 2,
                        "Radius must be positive and at most half the smallest size.");
                    break;
                case "cylinder":
                    var diameters = piece.Axis switch
                    {
                        "x" => (piece.Size[1], piece.Size[2]),
                        "y" => (piece.Size[0], piece.Size[2]),
                        "z" => (piece.Size[0], piece.Size[1]),
                        _ => throw new InvalidDataException($"Piece '{piece.Id}': Cylinder axis must be x, y or z."),
                    };
                    Check(diameters.Item1 == diameters.Item2, "Cylinder diameters across its axis must match.");
                    break;
                case "profile":
                    ValidateProfile(piece);
                    break;
                default:
                    Check(false, "Shape must be box, rounded, cylinder or profile.");
                    break;
            }
        }
    }

    private static void ValidateProfile(ToolPiece piece)
    {
        var profile = piece.Profile
            ?? throw new InvalidDataException($"Piece '{piece.Id}': Profile geometry is required.");
        var (u, v) = profile.Plane switch
        {
            "xy" => (0, 1),
            "xz" => (0, 2),
            "zy" => (2, 1),
            _ => throw new InvalidDataException($"Piece '{piece.Id}': Profile plane must be xy, xz or zy."),
        };
        CheckRing(profile.Points);
        foreach (var hole in profile.Holes)
            CheckRing(hole);

        void CheckRing(decimal[][]? ring)
        {
            if (ring is not { Length: >= 3 })
                throw new InvalidDataException($"Piece '{piece.Id}': Profile outline and holes each need at least three points.");
            foreach (var point in ring)
            {
                Require(point is { Length: 2 }, $"Piece '{piece.Id}': Profile points must give two coordinates.");
                Require(Within(point[0], u) && Within(point[1], v),
                    $"Piece '{piece.Id}': A profile point is outside the piece's box.");
            }
        }

        bool Within(decimal value, int axis) =>
            value >= piece.Min[axis] && value <= piece.Min[axis] + piece.Size[axis];
    }

    private static void Require(bool condition, string rule)
    {
        if (!condition)
            throw new InvalidDataException(rule);
    }
}
