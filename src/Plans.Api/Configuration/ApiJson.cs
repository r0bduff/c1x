using System.Text.Json;
using System.Text.Json.Serialization;
using Plans.Core.Engine;

namespace Plans.Api.Configuration;

/// <summary>
/// The one JSON style for the whole API, applied both to controllers and to the OpenAPI
/// document (which reads the minimal-API options), so the document always describes what is
/// actually sent: camelCase properties, enums as lowercase strings, decimals as JSON numbers.
/// </summary>
public static class ApiJson
{
    public static void Configure(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        // Numbers are numbers: the web default also reads "1" as 1, which would make every
        // number in the OpenAPI document "number or string". (Input values are text by design
        // and are read by their own converter.)
        options.NumberHandling = JsonNumberHandling.Strict;
        options.Converters.Add(new JsonStringEnumConverter(EnumNames.Instance, allowIntegerValues: false));
    }

    /// <summary>
    /// Enum values as lowercase strings: kebab-case (<c>lumber-treated</c>, <c>slide-in</c>,
    /// <c>catalog-ref</c>, as PE-D8 writes them), except units, which use the short names their
    /// stories give them (<c>in</c>, <c>ft</c>, <c>sqft</c>; ST-03, ST-04). Later units are kebab-case like the rest.
    /// </summary>
    private sealed class EnumNames : JsonNamingPolicy
    {
        public static readonly EnumNames Instance = new();

        public override string ConvertName(string name) => name switch
        {
            "Inches" => "in",
            "Feet" => "ft",
            "SquareFeet" => "sqft",
            nameof(PlanBuild.FirstBuild) => "firstBuild",
            nameof(PlanBuild.BuiltAndTested) => "builtAndTested",
            _ => KebabCaseLower.ConvertName(name),
        };
    }
}
