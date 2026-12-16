using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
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
        var shopping = (await Configure("TW-GC-01")).GetProperty("shopping");

        var groups = shopping.Items("groups").ToList();
        Assert.Equal(["materials", "reference"], groups.Select(g => g.Str("key")));
        Assert.Equal(
            [("2x4", 21, "each"), ("2x4-treated", 2, "each"), ("screw-3in", 1, "box"), ("screw-2-5in", 2, "box")],
            groups[0].Items("lines").Select(l => (l.Str("id"), l.GetProperty("quantity").GetInt32(), l.Str("unit"))));
        Assert.Equal("Skip if you have totes", groups[1].Str("note"));
        Assert.Equal(("greenmade-27", 20), (groups[1].Items("lines").Single().Str("id"), groups[1].Items("lines").Single().GetProperty("quantity").GetInt32()));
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
