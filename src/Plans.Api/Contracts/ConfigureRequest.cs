using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Plans.Core.Inputs;

namespace Plans.Api.Contracts;

/// <summary>
/// The body of a configure call (ST-08 Req 3): the inputs exactly as the user typed them, like
/// URL query values. Nothing is trusted yet; the engine cleans every value and says what it
/// changed.
/// </summary>
public sealed record ConfigureRequest
{
    /// <summary>The plan version to use; null (or left out) means the latest.</summary>
    public int? Version { get; init; }

    /// <summary>Input values by key, e.g. <c>{ "width": "30.3" }</c>. JSON numbers are accepted too.</summary>
    [JsonConverter(typeof(InputValuesConverter))]
    public IReadOnlyDictionary<string, string>? Inputs { get; init; }

    /// <summary>Repeating-group items by group key, e.g. <c>{ "drawers": [ { "height": "4" } ] }</c>.</summary>
    [JsonConverter(typeof(GroupValuesConverter))]
    public IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>? Groups { get; init; }

    public RawInputs ToRawInputs() => new()
    {
        Values = Inputs ?? RawInputs.Empty.Values,
        Groups = Groups ?? RawInputs.Empty.Groups,
    };
}

/// <summary>
/// Reads an object of input values. Each value may be a string (as in a URL), a JSON number
/// (kept as written, so <c>30.3</c> is <c>"30.3"</c>; an exponent form such as <c>3.03e1</c> is
/// written out as <c>30.3</c>) or <c>true</c>/<c>false</c>; a <c>null</c> value counts as not
/// sent. Anything else is malformed (400).
/// </summary>
internal sealed class InputValuesConverter : JsonConverter<IReadOnlyDictionary<string, string>>
{
    public override IReadOnlyDictionary<string, string> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("Input values must be a JSON object of key → value.");

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var key = reader.GetString()!;
            reader.Read();
            if (ReadValue(ref reader, key) is { } value)
                values[key] = value;
        }
        return values;
    }

    private static string? ReadValue(ref Utf8JsonReader reader, string key) => reader.TokenType switch
    {
        JsonTokenType.String => reader.GetString(),
        JsonTokenType.Number => NumberText(ref reader),
        JsonTokenType.True => "true",
        JsonTokenType.False => "false",
        JsonTokenType.Null => null,
        _ => throw new JsonException($"Input \"{key}\" must be a string, a number, true/false or null."),
    };

    /// <summary>
    /// The number as written, which is what the user typed and what a notice reports. Inputs only
    /// read plain decimals (like URL values), so an exponent form is written out in full; one too
    /// large for decimal stays as written, and the engine reports it as invalid.
    /// </summary>
    private static string NumberText(ref Utf8JsonReader reader)
    {
        var text = Encoding.UTF8.GetString(reader.HasValueSequence ? reader.ValueSequence.ToArray() : reader.ValueSpan);
        return text.AsSpan().IndexOfAny('e', 'E') >= 0 && reader.TryGetDecimal(out var value)
            ? value.ToString(CultureInfo.InvariantCulture)
            : text;
    }

    public override void Write(Utf8JsonWriter writer, IReadOnlyDictionary<string, string> value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        foreach (var (key, text) in value)
            writer.WriteString(key, text);
        writer.WriteEndObject();
    }
}

/// <summary>Reads <c>{ group: [ { key: value } ] }</c>, each item read like the top-level inputs.</summary>
internal sealed class GroupValuesConverter : JsonConverter<IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>>
{
    private static readonly InputValuesConverter Item = new();

    public override IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> Read(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("Groups must be a JSON object of group key → list of items.");

        var groups = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>(StringComparer.Ordinal);
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var key = reader.GetString()!;
            reader.Read();
            if (reader.TokenType != JsonTokenType.StartArray)
                throw new JsonException($"Group \"{key}\" must be a list of items.");

            var items = new List<IReadOnlyDictionary<string, string>>();
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                items.Add(Item.Read(ref reader, typeof(IReadOnlyDictionary<string, string>), options));
            groups[key] = items;
        }
        return groups;
    }

    public override void Write(Utf8JsonWriter writer, IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> value,
        JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        foreach (var (key, items) in value)
        {
            writer.WritePropertyName(key);
            writer.WriteStartArray();
            foreach (var item in items)
                Item.Write(writer, item, options);
            writer.WriteEndArray();
        }
        writer.WriteEndObject();
    }
}
