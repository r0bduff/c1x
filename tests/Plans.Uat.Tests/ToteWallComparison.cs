using System.Globalization;
using System.Text.Json;

namespace Plans.Uat.Tests;

/// <summary>
/// Compares a configure response with a tote wall golden case (EP-Tote-Wall/ST-04). Every expected
/// value comes from golden-cases.json; each difference is one line naming the case, the field, the
/// expected and the actual value.
/// </summary>
internal static class ToteWallComparison
{
    private const double AngleTolerance = 0.05; // golden-cases.json notes: angleDegrees within 0.05

    private static readonly JsonElement Golden = GoldenCases.Load("EP-Tote-Wall");

    public static JsonElement Case(string id) =>
        Golden.GetProperty("cases").EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);

    /// <summary>The plan the golden cases are for, from the file's <c>"plan": "tote-wall@1"</c>.</summary>
    public static (string Id, int Version) Plan()
    {
        var parts = Golden.GetProperty("plan").GetString()!.Split('@');
        return (parts[0], int.Parse(parts[1], CultureInfo.InvariantCulture));
    }

    /// <summary>Outcome, validation, braces and hardware (Req 3.3).</summary>
    public static IReadOnlyList<string> OutcomeBracesAndHardware(JsonElement golden, JsonElement response)
    {
        var differences = new Differences(golden.GetProperty("id").GetString()!);
        CompareOutcomeBracesAndHardware(differences, golden.GetProperty("expected"), response);
        return differences.Lines;
    }

    /// <summary>The above, plus the summary values, cut list and steps (Req 3.2). For a case that builds a rack.</summary>
    public static IReadOnlyList<string> EveryValue(JsonElement golden, JsonElement response)
    {
        var differences = new Differences(golden.GetProperty("id").GetString()!);
        var expected = golden.GetProperty("expected");
        CompareOutcomeBracesAndHardware(differences, expected, response);
        CompareSummary(differences, expected, response);
        CompareCutList(differences, expected, response);
        differences.Lists("steps",
            expected.GetProperty("steps").EnumerateArray().Select(s => s.GetString()!),
            response.GetProperty("steps").EnumerateArray().Select(s => s.GetProperty("title").GetString()!));
        return differences.Lines;
    }

    public static void AssertNone(IReadOnlyList<string> differences)
    {
        if (differences.Count > 0)
            Assert.Fail("UAT's tote wall differs from golden-cases.json:\n" + string.Join("\n", differences));
    }

    private static void CompareOutcomeBracesAndHardware(Differences differences, JsonElement expected, JsonElement response)
    {
        var outcome = expected.GetProperty("outcome").GetString()!;
        differences.Value("outcome", outcome, response.GetProperty("outcome").GetString()!);

        // Severity, code and input of every message (golden-cases.json notes).
        static string Message(JsonElement m) =>
            $"{m.GetProperty("severity").GetString()} {m.GetProperty("code").GetString()} {m.GetProperty("inputKey").GetString()}";
        differences.Lists("validation",
            expected.GetProperty("validation").EnumerateArray().Select(Message),
            response.GetProperty("validation").EnumerateArray().Select(Message));

        // An invalid case generates no parts at all.
        if (outcome == "invalid")
            differences.Value("parts", 0, response.GetProperty("parts").GetArrayLength());

        CompareBraces(differences, expected, response);

        // A code absent from the case means that hardware is not in the result.
        var wanted = expected.TryGetProperty("hardware", out var hardware)
            ? hardware.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32())
            : [];
        // A code listed twice shows both quantities, so it can't match and the line says why.
        var got = response.GetProperty("hardware").EnumerateArray()
            .GroupBy(h => h.GetProperty("code").GetString()!)
            .ToDictionary(g => g.Key, g => string.Join(" and ", g.Select(h => Text(h.GetProperty("quantity").GetInt32()))));
        foreach (var code in wanted.Keys.Union(got.Keys))
            differences.Value($"hardware {code}",
                wanted.TryGetValue(code, out var w) ? Text(w) : "none",
                got.TryGetValue(code, out var g) ? g : "none");
    }

    private static void CompareBraces(Differences differences, JsonElement expected, JsonElement response)
    {
        // A case with no "braces" (wall-mounted, or invalid) must have no brace parts.
        // The golden file lists braces left to right, so the response's are ordered by position.
        var wanted = expected.TryGetProperty("braces", out var braces) ? braces.EnumerateArray().ToList() : [];
        var parts = response.GetProperty("parts").EnumerateArray().ToList();
        var got = parts
            .Where(p => Str(p, "id").StartsWith("brace-", StringComparison.Ordinal)
                        || Str(p, "partNumber").StartsWith("X-", StringComparison.Ordinal))
            .OrderBy(p => Number(p.GetProperty("min"), "x"))
            .ThenBy(p => Str(p, "id"), StringComparer.Ordinal)
            .ToList();

        var wantedIds = wanted.Select(b => Str(b, "id")).ToList();
        var gotIds = got.Select(p => Str(p, "id")).ToList();
        if (!wantedIds.SequenceEqual(gotIds))
        {
            differences.Lists("braces", wantedIds, gotIds);
            return;
        }

        foreach (var (brace, part) in wanted.Zip(got))
        {
            var name = $"braces {Str(brace, "id")}";
            differences.Value($"{name} partNumber", Str(brace, "partNumber"), Str(part, "partNumber"));
            differences.Value($"{name} length", Number(brace, "length"), Number(part, "length"));

            // Both ends are cut across the full width, the same distance back from the long point.
            var endCut = Number(brace, "endCut");
            var cuts = part.GetProperty("cuts").EnumerateArray().Select(c => Number(c, "du")).ToList();
            if (cuts.Count != 2 || cuts.Any(du => du != endCut))
                differences.Add($"{name} endCut", $"{Text(endCut)} at both ends",
                    cuts.Count == 0 ? "no end cuts" : $"{Text(cuts.Count)} cut{(cuts.Count == 1 ? "" : "s")} at {string.Join(" and ", cuts.Select(Text))}");

            var rotation = part.GetProperty("rotation");
            if (rotation.ValueKind != JsonValueKind.Object)
            {
                differences.Add($"{name} angleDegrees", Text(Number(brace, "angleDegrees")), "none (the brace isn't turned)");
                continue;
            }

            var radians = Math.Atan2((double)Number(rotation, "rise"), (double)Number(rotation, "run"));
            var degrees = radians * 180 / Math.PI;
            if (Math.Abs(degrees - brace.GetProperty("angleDegrees").GetDouble()) > AngleTolerance)
                differences.Add($"{name} angleDegrees", Text(Number(brace, "angleDegrees")), degrees.ToString("0.##", CultureInfo.InvariantCulture));

            var expectedBays = brace.GetProperty("bays").GetInt32();
            var bays = BaysSpanned(parts, part, radians);
            if (bays is null)
                differences.Add($"{name} bays", Text(expectedBays), "unknown (no upright-0-back and upright-1-back to measure the bay from)");
            else
                differences.Value($"{name} bays", expectedBays, bays.Value);
        }
    }

    /// <summary>
    /// How many bays a brace crosses. The finished brace runs from the left face of one upright to
    /// the right face of another: its blank's length and width, turned by the brace's angle.
    /// Null when the first two back uprights can't be found once each.
    /// </summary>
    private static int? BaysSpanned(IReadOnlyList<JsonElement> parts, JsonElement brace, double radians)
    {
        var first = parts.Where(p => Str(p, "id") == "upright-0-back").ToList();
        var second = parts.Where(p => Str(p, "id") == "upright-1-back").ToList();
        if (first.Count != 1 || second.Count != 1)
            return null;

        var pitch = (double)(Number(second[0].GetProperty("min"), "x") - Number(first[0].GetProperty("min"), "x"));
        var uprightWidth = (double)Number(first[0].GetProperty("size"), "x");

        var span = (double)Number(brace, "length") * Math.Cos(radians) - (double)Number(brace, "width") * Math.Sin(radians);
        return (int)Math.Round((span - uprightWidth) / pitch);
    }

    private static void CompareSummary(Differences differences, JsonElement expected, JsonElement response)
    {
        var summary = response.GetProperty("summary").EnumerateArray().ToDictionary(s => Str(s, "key"));

        // The golden file's name for each value, and the response's summary key for it.
        foreach (var (field, key) in new[]
                 {
                     ("overallWidth", "overallWidth"), ("overallHeight", "overallHeight"), ("overallDepth", "overallDepth"),
                     ("toteCount", "toteCount"), ("boardLengthFeet", "boardLength"),
                 })
            differences.Value(field, Text(Number(expected, field)),
                summary.TryGetValue(key, out var value) ? Text(Number(value, "value")) : "none");

        // Rail heights table: columns Row, Rail top.
        differences.Lists("railTops",
            expected.GetProperty("railTops").EnumerateArray().Select(v => Text(v.GetDecimal())),
            summary.TryGetValue("railHeights", out var table)
                ? table.GetProperty("rows").EnumerateArray().Select(row => Text(Number(row[1], "value")))
                : []);
    }

    private static void CompareCutList(Differences differences, JsonElement expected, JsonElement response)
    {
        var wanted = expected.GetProperty("cutList").EnumerateArray().ToDictionary(c => Str(c, "partNumber"));
        var got = response.GetProperty("parts").EnumerateArray()
            .Where(p => Str(p, "role") == "cut")
            .GroupBy(p => Str(p, "partNumber"))
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var number in wanted.Keys.Union(got.Keys))
        {
            var name = $"cutList {number}";
            if (!wanted.TryGetValue(number, out var line) || !got.TryGetValue(number, out var parts))
            {
                differences.Add(name, wanted.ContainsKey(number) ? "listed" : "none", got.ContainsKey(number) ? "listed" : "none");
                continue;
            }

            differences.Value($"{name} qty", line.GetProperty("qty").GetInt32(), parts.Count);
            // Every part sharing a number must have the listed stock and size, not only the first.
            differences.Value($"{name} stock", Str(line, "stock"), Distinct(parts.Select(p => Str(p, "stock"))));
            foreach (var dimension in new[] { "length", "width", "thickness" })
                differences.Value($"{name} {dimension}", Text(Number(line, dimension)),
                    Distinct(parts.Select(p => Text(Number(p, dimension)))));
        }
    }

    private static string Distinct(IEnumerable<string> values) => string.Join(" and ", values.Distinct());

    private static string Str(JsonElement json, string property) => json.GetProperty(property).GetString()!;

    private static decimal Number(JsonElement json, string property) => json.GetProperty(property).GetDecimal();

    /// <summary>A number without trailing zeros: the API writes 91.500 for 91.5.</summary>
    private static string Text(decimal value) => value.ToString("0.############", CultureInfo.InvariantCulture);

    private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);

    private sealed class Differences(string caseId)
    {
        private readonly List<string> _lines = [];

        public IReadOnlyList<string> Lines => _lines;

        public void Add(string field, string expected, string actual) =>
            _lines.Add($"{caseId} {field}: expected {expected}, got {actual}");

        public void Value(string field, string expected, string actual)
        {
            if (expected != actual)
                Add(field, expected, actual);
        }

        public void Value(string field, int expected, int actual) => Value(field, Text(expected), Text(actual));

        public void Value(string field, decimal expected, decimal actual) => Value(field, Text(expected), Text(actual));

        public void Lists(string field, IEnumerable<string> expected, IEnumerable<string> actual) =>
            Value(field, $"[{string.Join(", ", expected)}]", $"[{string.Join(", ", actual)}]");
    }
}
