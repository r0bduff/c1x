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
    public async Task ST06_AC6_OpenApiDescribesTheCameraDirectionsAndExplodeOffset()
    {
        var document = await Document();
        var configure = Schema(document, "ConfigureResponseDto");
        var defaultView = configure.GetProperty("properties").GetProperty("defaultView");
        Assert.Equal("Vec3Dto", RefName(defaultView));
        Assert.Contains("defaultView", Required(configure));

        foreach (var (schemaName, field) in new[] { ("AssemblyStepDto", "view"), ("PartDto", "explode") })
        {
            var schema = Schema(document, schemaName);
            var property = schema.GetProperty("properties").GetProperty(field);
            var vector = property.TryGetProperty("oneOf", out var choices)
                ? Assert.Single(choices.EnumerateArray(), choice => choice.TryGetProperty("$ref", out _))
                : property;
            Assert.Equal("Vec3Dto", RefName(vector));
            Assert.DoesNotContain(field, Required(schema));
        }

        var components = Schema(document, "Vec3Dto").GetProperty("properties");
        foreach (var axis in new[] { "x", "y", "z" })
            Assert.Equal("number", components.GetProperty(axis).Str("type"));
    }

    [Fact]
    public async Task CR36_AC5_OpenApiDescribesTheOptionalTurnAxis()
    {
        var document = await Document();
        var rotation = Schema(document, "RotationDto");
        var about = rotation.GetProperty("properties").GetProperty("about");
        Assert.DoesNotContain("about", Required(rotation));
        Assert.Equal(["length", "width", "thickness"], Schema(document, RefName(about)).Items("enum").Select(e => e.GetString()));
    }

    [Fact]
    public async Task CR32_AC10_OpenApiDescribesTheWallHungFields()
    {
        var document = await Document();
        var steps = Schema(document, "AssemblyStepDto").GetProperty("properties");
        var detail = Schema(document, "PlanDetailDto");

        Assert.Equal("boolean", steps.GetProperty("anchor").Str("type"));
        Assert.Equal("boolean", detail.GetProperty("properties").GetProperty("wallHung").Str("type"));
        var notice = detail.GetProperty("properties").GetProperty("wallHungNotice");
        Assert.Contains("string", notice.GetProperty("type").GetRawText());
        Assert.DoesNotContain("wallHungNotice", Required(detail));
    }

    [Fact]
    public async Task CR27_AC4_OpenApiDescribesOptionalPlanContent()
    {
        var document = await Document();
        var detail = Schema(document, "PlanDetailDto");
        var configure = Schema(document, "ConfigureResponseDto");
        Assert.Contains(detail.GetProperty("properties").GetProperty("shortName").Items("type"), t => t.GetString() == "string");
        Assert.DoesNotContain("shortName", Required(detail));

        AssertOptionalList(detail, "tools", "PlanToolDto");
        AssertOptionalList(detail, "finishing", "FinishingNoteDto");
        AssertOptionalList(detail, "questions", "PlanQuestionDto");
        AssertOptionalList(configure, "glance", "GlanceFactDto");
        AssertOptionalList(configure, "assembly", "AssemblyNoteDto");

        Assert.Equal(["name", "use", "needed"], Required(Schema(document, "PlanToolDto")));
        Assert.Equal(["required", "helpful"], Schema(document, "ToolNeed").Items("enum").Select(n => n.GetString()));
        Assert.Equal(["title", "text"], Required(Schema(document, "FinishingNoteDto")));
        Assert.Equal(["question", "answer"], Required(Schema(document, "PlanQuestionDto")));
        Assert.Equal(["key", "value"], Required(Schema(document, "GlanceFactDto")));
        Assert.Equal(["letters", "text"], Required(Schema(document, "AssemblyNoteDto")));

        var single = Schema(document, "SummaryValueDtoSingleSummaryValueDto");
        Assert.Equal("boolean", single.GetProperty("properties").GetProperty("showInHolds").Str("type"));
        Assert.DoesNotContain("showInHolds", Required(single));

        static void AssertOptionalList(JsonElement parent, string name, string item)
        {
            Assert.DoesNotContain(name, Required(parent));
            Assert.Equal(item, RefName(parent.GetProperty("properties").GetProperty(name).GetProperty("items")));
        }
    }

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
            ["plan", "outcome", "defaultView", "inputs", "inputText", "notices", "validation", "checks", "reference", "parts", "hardware", "steps", "summary", "extent", "buyList", "shopping"],
            Required(response));
        Assert.Equal(["ok", "invalid"], Schema(document, RefName(response.GetProperty("properties").GetProperty("outcome")))
            .Items("enum").Select(e => e.GetString()));

        foreach (var status in new[] { "400", "404", "429" })
            Assert.True(responses.GetProperty(status).GetProperty("content").TryGetProperty("application/problem+json", out _), status);

        // A malformed body's 400 says which field was wrong, in "errors".
        var badRequest = responses.GetProperty("400").GetProperty("content").GetProperty("application/problem+json").GetProperty("schema");
        Assert.Equal("ValidationProblemDetails", RefName(badRequest));
    }

    [Fact]
    public async Task ST01_Req7_TheDocumentDescribesTheLockTheKeyAndMe()
    {
        var document = await Document();
        var paths = document.GetProperty("paths");

        foreach (var (path, verb) in new[] { ("/api/v1/plans/{id}", "get"), ("/api/v1/plans/{id}/configure", "post"), ("/api/v1/me", "get"), ("/api/v1/unlock/confirm", "post"), ("/api/v1/unlock/check", "post") })
            Assert.Contains(paths.GetProperty(path).GetProperty(verb).Items("parameters"),
                p => p.Str("name") == "X-Device-Key" && p.Str("in") == "header");
        foreach (var (schema, property) in new[] { ("ConfigureResponseDto", "locked"), ("ConfigureResponseDto", "boardLayout"), ("PlanDetailDto", "owned") })
        {
            Assert.True(Schema(document, schema).GetProperty("properties").TryGetProperty(property, out _), property);
            Assert.DoesNotContain(property, Required(Schema(document, schema)));
        }
        Assert.Equal(["planId", "orderNumber"], Required(Schema(document, "MePlanDto")));
    }

    [Theory]
    [InlineData("CutDto", "kind", new[] { "hole", "slot", "clip", "bevel" })]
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
        Assert.Equal(["integer", "null"], part.GetProperty("step").Items("type").Select(t => t.GetString()).Order());

        var role = Schema(document, "PartRole");
        Assert.Equal("string", role.Str("type"));
        Assert.Equal(["cut", "reference", "hardware", "context"], role.Items("enum").Select(e => e.GetString()));
        Assert.Equal(["in", "count", "sqft", "ft", "degrees", "cubic-feet"], Schema(document, "SummaryUnit").Items("enum").Select(e => e.GetString()));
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
    public async Task CR34_AC5_TheReferenceSnapshotSchemaDescribesChoices()
    {
        var document = await Document();

        var snapshot = Schema(document, "ReferenceSnapshotDto");
        Assert.Contains("choices", Required(snapshot));
        Assert.Equal(["id", "name", "facts", "note"], Schema(document, "CatalogChoiceDto").GetProperty("properties").EnumerateObject().Select(p => p.Name));
        Assert.Equal(["label", "text"], Required(Schema(document, "CatalogFactDto")));
    }

    [Fact]
    public async Task CR22_AC7_PartsDescribeAnOptionalLetter()
    {
        var document = await Document();
        var part = Schema(document, "PartDto");

        var letter = part.GetProperty("properties").GetProperty("letter");
        Assert.Equal(["null", "string"], letter.Items("type").Select(t => t.GetString()).Order());
        Assert.DoesNotContain("letter", Required(part));
        Assert.Contains("partNumber", Required(part));
    }

    [Fact]
    public async Task CR31_AC5_TheConfigureSchemaDescribesMotion()
    {
        var document = await Document();
        var properties = Schema(document, "ConfigureResponseDto").GetProperty("properties");
        var pivots = properties.GetProperty("pivots");
        var slides = properties.GetProperty("slides");
        Assert.Equal("array", pivots.Str("type"));
        Assert.Equal("array", slides.Str("type"));

        var pivot = Schema(document, RefName(pivots.GetProperty("items")));
        var slide = Schema(document, RefName(slides.GetProperty("items")));
        Assert.Equal(["id", "axis", "origin", "openAngle"], Required(pivot));
        Assert.Equal(["id", "axis", "openDistance"], Required(slide));
        var pivotFields = pivot.GetProperty("properties");
        var slideFields = slide.GetProperty("properties");
        Assert.Equal("Vec3Dto", RefName(pivotFields.GetProperty("origin")));
        Assert.Equal("number", pivotFields.GetProperty("openAngle").Str("type"));
        Assert.Equal("number", slideFields.GetProperty("openDistance").Str("type"));
        Assert.Equal("Axis", RefName(pivotFields.GetProperty("axis")));
        Assert.Equal("Axis", RefName(slideFields.GetProperty("axis")));
        Assert.Equal(["x", "y", "z"], Schema(document, "Axis").Items("enum").Select(e => e.GetString()));

        var part = Schema(document, "PartDto");
        Assert.DoesNotContain("movesWith", Required(part));
        var movesWith = part.GetProperty("properties").GetProperty("movesWith");
        Assert.Equal(["null", "string"], movesWith.Items("type").Select(t => t.GetString()).Order());
    }

    [Fact]
    public async Task CR11_AC3_TheConfigureResponseSchemaHasExtent()
    {
        var document = await Document();
        var response = Schema(document, "ConfigureResponseDto");

        // Always present on the wire, and null when the result is invalid.
        Assert.Contains("extent", Required(response));
        var extent = response.GetProperty("properties").GetProperty("extent");
        Assert.Contains(extent.Items("oneOf"), s => s.TryGetProperty("type", out var t) && t.GetString() == "null");
        var reference = Assert.Single(extent.Items("oneOf"), s => s.TryGetProperty("$ref", out _));

        var schema = Schema(document, RefName(reference));
        Assert.Equal(["min", "size", "widthText", "heightText", "depthText"], Required(schema));
        var properties = schema.GetProperty("properties");
        Assert.Equal("Vec3Dto", RefName(properties.GetProperty("min")));
        Assert.Equal("Vec3Dto", RefName(properties.GetProperty("size")));
        foreach (var text in new[] { "widthText", "heightText", "depthText" })
            Assert.Equal("string", properties.GetProperty(text).Str("type"));
    }

    [Fact]
    public async Task CR13_AC4_SummaryTextSaysHowInchesAndFeetAreWritten_AndThereIsNoFtinUnit()
    {
        var document = await Document();

        Assert.Equal(["in", "count", "sqft", "ft", "degrees", "cubic-feet"], Schema(document, "SummaryUnit").Items("enum").Select(e => e.GetString()));
        foreach (var name in new[] { "SummaryValueDtoSingleSummaryValueDto", "SummaryCellDtoNumberCellDto" })
        {
            var text = Schema(document, name).GetProperty("properties").GetProperty("text").Str("description");
            Assert.Contains("in = inches", text);
            Assert.Contains("ft = feet and inches", text);
        }
    }

    [Fact]
    public async Task CR16_AC6_ChecksAreDescribedWithTheThreeStatuses()
    {
        var document = await Document();

        var checks = Schema(document, "ConfigureResponseDto").GetProperty("properties").GetProperty("checks");
        Assert.Equal("array", checks.Str("type"));
        var check = Schema(document, RefName(checks.GetProperty("items")));
        Assert.Equal(["code", "status", "title", "detail", "inputKey", "view", "limit", "values", "fix"], Required(check));

        var properties = check.GetProperty("properties");
        Assert.Equal(["ok", "warn", "fail"], Schema(document, RefName(properties.GetProperty("status"))).Items("enum").Select(e => e.GetString()));
        Assert.Equal("string", properties.GetProperty("title").Str("type"));
        Assert.Equal(["null", "string"], properties.GetProperty("detail").Items("type").Select(t => t.GetString()).Order());
        Assert.Equal(["null", "string"], properties.GetProperty("view").Items("type").Select(t => t.GetString()).Order());

        var limit = properties.GetProperty("limit");
        Assert.Contains(limit.Items("oneOf"), s => s.TryGetProperty("type", out var t) && t.GetString() == "null");
        var limitSchema = Schema(document, RefName(Assert.Single(limit.Items("oneOf"), s => s.TryGetProperty("$ref", out _))));
        Assert.Equal(["axis", "value", "valueText", "label"], Required(limitSchema));
        Assert.Equal("number", limitSchema.GetProperty("properties").GetProperty("value").Str("type"));

        // CR-16 AC2: validation is unchanged, so its severity is still only error or warning.
        Assert.Equal(["error", "warning"], Schema(document, "ValidationSeverity").Items("enum").Select(e => e.GetString()));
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
    public async Task CR10_Req4_ThePlanDetailSchemaHasShowcase()
    {
        var document = await Document();
        var detail = Schema(document, "PlanDetailDto");

        Assert.Contains("showcase", Required(detail));
        var showcase = detail.GetProperty("properties").GetProperty("showcase");
        Assert.Equal("array", showcase.Str("type"));

        var preset = Schema(document, RefName(showcase.GetProperty("items")));
        Assert.Equal(["name", "inputs"], Required(preset));
        Assert.Equal("string", preset.GetProperty("properties").GetProperty("name").Str("type"));
        Assert.Equal("string", preset.GetProperty("properties").GetProperty("inputs")
            .GetProperty("additionalProperties").Str("type"));
    }

    [Fact]
    public async Task CR26_AC7_TheDocumentDescribesCommonSizesAndCheckFixes()
    {
        var document = await Document();

        var detail = Schema(document, "PlanDetailDto");
        Assert.Contains("commonSizes", Required(detail));
        var size = Schema(document, RefName(detail.GetProperty("properties").GetProperty("commonSizes").GetProperty("items")));
        Assert.Equal(["name", "label", "inputs"], Required(size));

        var check = Schema(document, "CheckDto").GetProperty("properties");
        var fix = Schema(document, RefName(Assert.Single(check.GetProperty("fix").Items("oneOf"), s => s.TryGetProperty("$ref", out _))));
        Assert.Equal(["text", "label", "inputs"], Required(fix));
    }

    [Fact]
    public async Task ST08_Req5_TheDocumentIsNotServedOutsideDevelopment()
    {
        using var app = new ApiFactory();

        var response = await app.CreateClient().GetAsync("/openapi/v1.json");

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ST01_AC4_TheDocumentIsServedInUat()
    {
        using var app = new ApiFactory { Environment = "UAT" };

        var document = await app.CreateClient().GetJson("/openapi/v1.json");

        Assert.True(document.GetProperty("paths").TryGetProperty("/api/v1/health", out _));
    }

    [Fact]
    public async Task ST01_AC4_TheDocumentIs404InProductionNotTheSpaPage()
    {
        // With a built Angular app in wwwroot, an unknown path gets index.html; /openapi/* must not.
        var webRoot = Directory.CreateTempSubdirectory("c1x-wwwroot-");
        try
        {
            File.WriteAllText(Path.Combine(webRoot.FullName, "index.html"), "<!doctype html><title>spa</title>");
            using var app = new ApiFactory { Environment = "Production", WebRoot = webRoot.FullName };
            using var client = app.CreateClient();

            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/openapi/v1.json")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/openapi/v1")).StatusCode); // no extension: the /openapi fallback
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/tote-wall")).StatusCode); // the SPA fallback still works
        }
        finally
        {
            webRoot.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ST01_Req5_TheHealthResponseIsDocumented()
    {
        var document = await Document();

        var get = document.GetProperty("paths").GetProperty("/api/v1/health").GetProperty("get");
        Assert.False(string.IsNullOrEmpty(get.Str("description")));
        var ok = get.GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("schema");
        var health = Schema(document, RefName(ok));
        Assert.Equal(["status", "version", "commit", "builtAt", "environment"], Required(health));
        foreach (var property in health.GetProperty("properties").EnumerateObject())
            Assert.False(string.IsNullOrEmpty(property.Value.Str("description")), property.Name);
    }
}
