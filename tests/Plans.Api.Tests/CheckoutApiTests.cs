using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Payments;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Core.Plans.FileCabinetWorkbench;
using Plans.Core.Tests.Engine;

namespace Plans.Api.Tests;

/// <summary>
/// EP-Paid-Plans/ST-02 where no database is needed: what checkout asks Stripe for and what is refused.
/// Purchases, claim and refunds are in Plans.Data.Tests' CheckoutTests.
/// </summary>
public class CheckoutApiTests
{
    private const string Checkout = "/api/v1/checkout";
    private static readonly object Cart = new { planIds = new[] { "test-shelf" } };

    [Fact]
    public async Task ST02_AC1_CheckoutAsksStripeForTheFirstBuildPriceThroughManagedPayments()
    {
        var stripe = new FakeStripe();
        using var app = App(stripe, Paid());
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(Checkout, Cart);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(FakeStripe.CheckoutUrl, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString());
        var sent = Assert.Single(stripe.Created);
        Assert.Equal("750", sent["line_items[0][price_data][unit_amount]"]);
        Assert.Equal("usd", sent["line_items[0][price_data][currency]"]);
        Assert.Equal("Test shelf", sent["line_items[0][price_data][product_data][name]"]);
        Assert.Equal(StripeApi.TaxCode, sent["line_items[0][price_data][product_data][tax_code]"]);
        Assert.Equal("true", sent["managed_payments[enabled]"]);
        Assert.Equal("true", sent["allow_promotion_codes"]);
        Assert.Equal("payment", sent["mode"]);
        Assert.Equal("test-shelf", sent["metadata[planIds]"]);
        Assert.Equal("test-shelf", sent["line_items[0][price_data][product_data][metadata][planId]"]);
        Assert.Equal(FakeStripe.SiteUrl + "/plans?session_id={CHECKOUT_SESSION_ID}", sent["success_url"]);
        Assert.Equal(FakeStripe.SiteUrl + "/plans", sent["cancel_url"]);
        Assert.Equal((StripeApi.Version, "Bearer " + FakeStripe.SecretKey), stripe.Headers);
    }

    [Fact]
    public async Task CR04_AC2_WorkbenchCheckoutAsksStripeForFullPrice()
    {
        var stripe = new FakeStripe();
        using var app = App(stripe, new FileCabinetWorkbenchV2());
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(Checkout, new { planIds = new[] { "file-cabinet-workbench" } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("1500", Assert.Single(stripe.Created)["line_items[0][price_data][unit_amount]"]);
    }

    [Fact]
    public async Task ST02_AC2_APriceInTheRequestIsIgnored()
    {
        var stripe = new FakeStripe();
        using var app = App(stripe, Paid());
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(Checkout, new { planIds = new[] { "test-shelf" }, price = 1, priceCents = 1, unit_amount = 1 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("750", Assert.Single(stripe.Created)["line_items[0][price_data][unit_amount]"]);
    }

    [Fact]
    public async Task ST02_AC3_ABadOrStaleSignatureIsRefused()
    {
        using var app = App(new FakeStripe(), Paid());
        using var client = app.CreateClient();
        const string paid = """{"type":"checkout.session.completed","data":{"object":{"payment_status":"paid"}}}""";

        foreach (var signature in new[]
        {
            null, "", "t=1,v1=00", "nonsense", FakeStripe.Sign(paid, secret: "whsec_other"),
            FakeStripe.Sign(paid, DateTimeOffset.UtcNow.AddMinutes(-6)), FakeStripe.Sign(paid + " "),
        })
        {
            using var response = await FakeStripe.Send(client, paid, signature);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public async Task ST02_AC7_FreeAndUnreleasedPlansAreNotForSale()
    {
        foreach (var plan in new[] { new TestShelfPlan(), new TestShelfPlan(paid: true, coming: true) })
        {
            var stripe = new FakeStripe();
            // UAT's setting: the unreleased plan is served, and still not sold.
            using var app = App(stripe, plan, showUnreleased: true);
            using var client = app.CreateClient();

            using var response = await client.PostAsJsonAsync(Checkout, Cart);

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("test-shelf", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("planIds")[0].GetString());
            Assert.Empty(stripe.Created);
        }

        // "A plan the device owns" needs a purchase: CheckoutTests, AC5.
    }

    [Fact]
    public async Task PAD34_TheCartIsOneCheckoutWithALinePerPlanAtTheCatalogsPrice()
    {
        var stripe = new FakeStripe();
        using var app = App(stripe, [Paid(), new FileCabinetWorkbenchV2()]);
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(Checkout,
            new { planIds = new[] { "file-cabinet-workbench", "test-shelf", "test-shelf" } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sent = Assert.Single(stripe.Created);
        Assert.Equal("file-cabinet-workbench,test-shelf", sent["metadata[planIds]"]);
        Assert.Equal(("1500", "750"),
            (sent["line_items[0][price_data][unit_amount]"], sent["line_items[1][price_data][unit_amount]"]));
        Assert.DoesNotContain("line_items[2][quantity]", sent.Keys);
    }

    [Fact]
    public async Task PAD34_OneRefusedPlanStopsTheCheckoutAndIsNamed()
    {
        var stripe = new FakeStripe();
        using var app = App(stripe, Paid());
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(Checkout, new { planIds = new[] { "test-shelf", "gone" } });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(["gone"], (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("planIds")
            .EnumerateArray().Select(id => id.GetString()!));
        using var empty = await client.PostAsJsonAsync(Checkout, new { planIds = Array.Empty<string>() });
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Empty(stripe.Created);
    }

    [Fact]
    public async Task ST02_Req2_TheEleventhCheckoutInAMinuteIsRefused()
    {
        using var app = App(new FakeStripe(), Paid());
        using var client = app.CreateClient();
        for (var i = 0; i < 10; i++)
        {
            using var ok = await client.PostAsJsonAsync(Checkout, Cart);
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        using var limited = await client.PostAsJsonAsync(Checkout, Cart);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }

    [Fact]
    public async Task ST02_Req2_WhenStripeCannotBeReachedCheckoutAnswers502()
    {
        using var app = App(new FakeStripe { Down = true }, Paid());
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(Checkout, Cart);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Fact]
    public async Task ST02_Req5_WithNoKeysCheckoutAndTheWebhookAnswer503AndHealthPasses()
    {
        using var app = App(new FakeStripe(), Paid(), keys: false);
        using var client = app.CreateClient();

        using var checkout = await client.PostAsJsonAsync(Checkout, Cart);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, checkout.StatusCode);
        using var webhook = await FakeStripe.Send(client, "{}", FakeStripe.Sign("{}"));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, webhook.StatusCode);
        using var health = await client.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    private static TestShelfPlan Paid() => new(paid: true, priceCents: 1500, build: PlanBuild.FirstBuild);

    // No device key is sent, so nothing here reaches the database.
    private static WebApplicationFactory<Program> App(
        FakeStripe stripe, IPlanGenerator plan, bool keys = true, bool showUnreleased = false) =>
        App(stripe, [plan], keys, showUnreleased);

    private static WebApplicationFactory<Program> App(
        FakeStripe stripe, IPlanGenerator[] plans, bool keys = true, bool showUnreleased = false) =>
        new ApiFactory
        {
            Plans = plans,
            ShowUnreleased = showUnreleased,
            Settings = new Dictionary<string, string>
            {
                ["SITE_URL"] = FakeStripe.SiteUrl,
                ["STRIPE_SECRET_KEY"] = keys ? FakeStripe.SecretKey : "",
                ["STRIPE_WEBHOOK_SECRET"] = keys ? FakeStripe.WebhookSecret : "",
            },
        }.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddHttpClient<StripeApi>().ConfigurePrimaryHttpMessageHandler(() => stripe)));
}
