using System.Text.Json;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Reference;
using Plans.Core.Shopping;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>EP-Plan-Engine/CR-25 through the real API: the configure response carries the shopping list.</summary>
public class ShoppingApiTests
{
    private static async Task<JsonElement> Configure(string goldenId, IReadOnlyDictionary<string, string>? settings = null)
    {
        using var app = new ApiFactory
        {
            Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
            Settings = settings ?? new Dictionary<string, string>(),
        };
        return await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure",
            JsonSerializer.Serialize(new { inputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case(goldenId)) }));
    }

    private static IEnumerable<string> Urls(JsonElement response) =>
        response.GetProperty("shopping").Items("groups").SelectMany(g => g.Items("lines")).SelectMany(l => l.Items("links")).Select(l => l.Str("url"));

    [Fact]
    public async Task CR25_AC1_AC2_TheResponseCarriesTheShoppingListInTheShapeTheStoryWrites()
    {
        var shopping = (await Configure("TW-GC-25")).GetProperty("shopping");
        var expected = ToteWallTestKit.Case("TW-GC-25").GetProperty("expected").GetProperty("shopping");

        // TW-GC-25 is TW-GC-01's build; its groups, notes, ids, quantities and units come through the JSON as written.
        static IEnumerable<(string?, string?, string?, string)> Shape(JsonElement shopping) =>
            shopping.Items("groups").Select(g => (g.Str("key"), g.Str("title"),
                g.TryGetProperty("note", out var note) && note.ValueKind == JsonValueKind.String ? note.GetString() : null,
                string.Join("; ", g.Items("lines").Select(l => $"{l.Str("id")} {l.GetProperty("quantity").GetInt32()} {l.Str("unit")}"))));
        Assert.Equal(Shape(expected), Shape(shopping));
        Assert.Equal(expected.GetProperty("affiliate").GetBoolean(), shopping.GetProperty("affiliate").GetBoolean());
        Assert.True(shopping.GetProperty("estimate").GetInt32() > 0);
    }

    [Fact]
    public async Task CR25_AC5_WithNoTagsTheLinksArePlainAndAffiliateIsFalse()
    {
        var response = await Configure("TW-GC-01");

        Assert.False(response.GetProperty("shopping").GetProperty("affiliate").GetBoolean());
        Assert.All(Urls(response), url => Assert.DoesNotContain("tag=", url));
    }

    [Fact]
    public async Task CR25_AC5_WithBothTagsEachStoresLinksCarryItsTag()
    {
        var response = await Configure("TW-GC-01", new Dictionary<string, string>
        {
            ["Stores:HomeDepot:Tag"] = "c1x-hd", ["Stores:Lowes:Tag"] = "c1x lowes",
        });

        Assert.True(response.GetProperty("shopping").GetProperty("affiliate").GetBoolean());
        var links = response.GetProperty("shopping").Items("groups").SelectMany(g => g.Items("lines")).SelectMany(l => l.Items("links")).ToList();
        Assert.All(links.Where(l => l.Str("store") == "home-depot"), l => Assert.EndsWith("?tag=c1x-hd", l.Str("url")));
        Assert.All(links.Where(l => l.Str("store") == "lowes"), l => Assert.EndsWith("?tag=c1x%20lowes", l.Str("url")));
        // The tote's store has no tag: its link stays plain.
        Assert.All(links.Where(l => l.Str("store") == "costco"), l => Assert.DoesNotContain("tag=", l.Str("url")));
    }

    [Fact]
    public void CR25_AC5_ATagJoinsALinkThatAlreadyHasAQueryWithAnAmpersand()
    {
        // The seeded store links are search pages (".../search?searchTerm=..."), so the tag must not add a second '?'.
        var list = new ShoppingList([new ShoppingGroup(ShoppingList.MaterialsKey, "Lumber and hardware", null,
            [new ShoppingLine("2x4", "2x4 8 ft", null, 1, ShoppingUnit.Each, 428,
                [new StoreLink("lowes", "https://www.lowes.com/search?searchTerm=2x4")])])]);

        var dto = ShoppingDto.From(list, new StoresOptions { Lowes = new StoreOptions { Tag = "c1x" } });

        Assert.Equal("https://www.lowes.com/search?searchTerm=2x4&tag=c1x", dto.Groups[0].Lines[0].Links[0].Url);
    }

    [Fact]
    public async Task CR25_AC5_OneTagTagsOnlyThatStoresLinks()
    {
        var response = await Configure("TW-GC-01", new Dictionary<string, string> { ["Stores:Lowes:Tag"] = "c1x-lowes" });

        Assert.True(response.GetProperty("shopping").GetProperty("affiliate").GetBoolean());
        var links = response.GetProperty("shopping").Items("groups").SelectMany(g => g.Items("lines")).SelectMany(l => l.Items("links")).ToList();
        Assert.All(links.Where(l => l.Str("store") == "home-depot"), l => Assert.DoesNotContain("tag=", l.Str("url")));
        Assert.All(links.Where(l => l.Str("store") == "lowes"), l => Assert.Contains("tag=c1x-lowes", l.Str("url")));
    }

    [Fact]
    public async Task CR25_AC7_AnInvalidCallHasNoShopping()
    {
        var response = await Configure("TW-GC-08");

        Assert.Equal("invalid", response.Str("outcome"));
        Assert.Equal(JsonValueKind.Null, response.GetProperty("shopping").ValueKind);
    }

    [Fact]
    public async Task CR37_AC5_TheOpenApiDocumentDescribesGlazingFeetAndALineWithNoPrice()
    {
        using var app = new ApiFactory { Environment = "Development" };
        var document = await app.CreateClient().GetJson("/openapi/v1.json");
        var schemas = document.GetProperty("components").GetProperty("schemas");

        Assert.Equal("boolean", schemas.GetProperty("StockSpecDto").GetProperty("properties").GetProperty("glazing").Str("type"));
        Assert.Contains("ft", schemas.GetProperty("ShoppingUnitDto").GetProperty("enum").EnumerateArray().Select(v => v.GetString()));
        var priceEach = schemas.GetProperty("ShoppingLineDto").GetProperty("properties").GetProperty("priceEach");
        Assert.Contains("null", priceEach.GetProperty("type").EnumerateArray().Select(v => v.GetString()));
    }

    [Fact]
    public async Task CR25_AC8_TheOpenApiDocumentDescribesShopping()
    {
        using var app = new ApiFactory { Environment = "Development" };
        var document = await app.CreateClient().GetJson("/openapi/v1.json");
        var schemas = document.GetProperty("components").GetProperty("schemas");

        Assert.Contains("shopping", schemas.GetProperty("ConfigureResponseDto").GetProperty("properties").EnumerateObject().Select(p => p.Name));
        Assert.Equal(["groups", "estimate", "affiliate"], schemas.GetProperty("ShoppingDto").GetProperty("properties").EnumerateObject().Select(p => p.Name));
        Assert.Equal(["id", "item", "use", "quantity", "unit", "priceEach", "links"],
            schemas.GetProperty("ShoppingLineDto").GetProperty("properties").EnumerateObject().Select(p => p.Name));
    }
}
