using System.Net;
using System.Text.Json;
using Plans.Api.Tests.Infrastructure;

namespace Plans.Api.Tests;

/// <summary>ST-08 Req 5: the OpenAPI document describes the three endpoints accurately enough to generate a TypeScript client.</summary>
public class OpenApiTests
{
    private static async Task<JsonElement> Document()
    {
        using var app = new ApiFactory { Environment = "Development" };
        return await app.CreateClient().GetJson("/openapi/v1.json");
    }

    private static JsonElement Schema(JsonElement document, string name) =>
        document.GetProperty("components").GetProperty("schemas").GetProperty(name);

    private static string RefName(JsonElement schema) => schema.Str("$ref").Split('/')[^1];

    private static string[] Required(JsonElement schema) =>
        schema.TryGetProperty("required", out var required) ? [.. required.EnumerateArray().Select(r => r.GetString()!)] : [];

    [Fact]
    public async Task ST08_AC8_HasTheThreePathsAndTheConfigureResponseSchema()
    {
        var document = await Document();

        var paths = document.GetProperty("paths");
        Assert.True(paths.GetProperty("/api/v1/plans").TryGetProperty("get", out _));
        Assert.True(paths.GetProperty("/api/v1/plans/{id}").TryGetProperty("get", out _));
        var configure = paths.GetProperty("/api/v1/plans/{id}/configure").GetProperty("post");

        var responses = configure.GetProperty("responses");
        var ok = responses.GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("schema");
        var response = Schema(document, RefName(ok));
        Assert.Equal(
            ["plan", "outcome", "inputs", "notices", "validation", "reference", "parts", "hardware", "steps", "summary"],
            Required(response));
        Assert.Equal(["ok", "invalid"], Schema(document, RefName(response.GetProperty("properties").GetProperty("outcome")))
            .Items("enum").Select(e => e.GetString()));

        foreach (var status in new[] { "400", "404", "429" })
            Assert.True(responses.GetProperty(status).GetProperty("content").TryGetProperty("application/problem+json", out _), status);

        // A malformed body's 400 says which field was wrong, in "errors".
        var badRequest = responses.GetProperty("400").GetProperty("content").GetProperty("application/problem+json").GetProperty("schema");
        Assert.Equal("ValidationProblemDetails", RefName(badRequest));
    }

    [Theory]
    [InlineData("CutDto", "kind", new[] { "hole", "slot", "clip" })]
    [InlineData("SummaryValueDto", "kind", new[] { "single", "table" })]
    [InlineData("SummaryCellDto", "kind", new[] { "text", "number" })]
    [InlineData("InputDto", "type", new[] { "number", "choice", "bool", "catalog-ref", "repeating-group" })]
    public async Task ST08_Req5_PolymorphicTypesHaveADiscriminatorEveryVariantRequires(string type, string discriminator, string[] kinds)
    {
        var document = await Document();

        var schema = Schema(document, type);
        var mapping = schema.GetProperty("discriminator");
        Assert.Equal(discriminator, mapping.Str("propertyName"));
        var variants = mapping.GetProperty("mapping").EnumerateObject().ToList();
        Assert.Equal(kinds, variants.Select(v => v.Name));

        foreach (var variant in variants)
        {
            var variantSchema = Schema(document, variant.Value.GetString()!.Split('/')[^1]);
            Assert.Contains(discriminator, Required(variantSchema));
            Assert.Equal([variant.Name], variantSchema.GetProperty("properties").GetProperty(discriminator)
                .Items("enum").Select(e => e.GetString()));
        }
    }

    [Fact]
    public async Task ST08_Req5_NumbersAreNumbersAndEnumsAreStrings()
    {
        var document = await Document();
        var part = Schema(document, "PartDto").GetProperty("properties");

        Assert.Equal("number", part.GetProperty("length").Str("type"));
        Assert.Equal("integer", part.GetProperty("step").Str("type"));

        var role = Schema(document, "PartRole");
        Assert.Equal("string", role.Str("type"));
        Assert.Equal(["cut", "reference"], role.Items("enum").Select(e => e.GetString()));
        Assert.Equal(["in", "count", "sqft"], Schema(document, "SummaryUnit").Items("enum").Select(e => e.GetString()));
    }

    [Fact]
    public async Task ST08_Req5_NullabilityMatchesTheWire()
    {
        var document = await Document();
        var part = Schema(document, "PartDto");
        var properties = part.GetProperty("properties");

        // Always present (so required), and null when not turned.
        Assert.Contains("rotation", Required(part));
        Assert.Contains(properties.GetProperty("rotation").Items("oneOf"), s => s.TryGetProperty("type", out var t) && t.GetString() == "null");
        Assert.Equal(["null", "string"], properties.GetProperty("group").Items("type").Select(t => t.GetString()).Order());

        // Never null.
        Assert.Equal("string", properties.GetProperty("lengthText").Str("type"));
        Assert.Equal("array", properties.GetProperty("cuts").Str("type"));
    }

    [Fact]
    public async Task ST08_Req5_TheRequestTakesStringValues()
    {
        var document = await Document();
        var request = Schema(document, "ConfigureRequest").GetProperty("properties");

        Assert.Equal("string", request.GetProperty("inputs").GetProperty("additionalProperties").Str("type"));
        Assert.Equal(["integer", "null"], request.GetProperty("version").Items("type").Select(t => t.GetString()).Order());
    }

    [Fact]
    public async Task ST08_Req5_TheDocumentIsNotServedOutsideDevelopment()
    {
        using var app = new ApiFactory();

        var response = await app.CreateClient().GetAsync("/openapi/v1.json");

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }
}
