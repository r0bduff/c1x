using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Plans.Api.Payments;
using Plans.Api.Tests.Infrastructure;

namespace Plans.Api.Tests;

/// <summary>What Stripe is asked for a build code (EP-Site-Shell/ST-18). The whole send: <c>ShareYourBuildTests</c>.</summary>
public sealed class BuildCodeTests
{
    [Fact]
    public async Task ST18_AC2_AMissingCouponIsMadeOnceAtHalfOffAndTheCodeAfterIt()
    {
        var stripe = new FakeStripe();
        var api = Api(stripe);

        Assert.Equal("BUILDCODE1", await api.CreateBuildCodeAsync("first", default));
        Assert.Equal("BUILDCODE2", await api.CreateBuildCodeAsync("second", default));

        Assert.Equal(new Dictionary<string, string>
        {
            ["id"] = "show-us-your-build-50",
            ["name"] = "Build photos, 50% off",
            ["percent_off"] = "50",
            ["duration"] = "once",
        }, Assert.Single(stripe.Coupons));
        Assert.All(stripe.CodeRequests, r => Assert.Equal(
            new Dictionary<string, string> { ["coupon"] = "show-us-your-build-50", ["max_redemptions"] = "1" }, r));
    }

    [Fact]
    public async Task ST18_AC2_AnExistingCouponIsNotMadeAgain()
    {
        var stripe = new FakeStripe { HasCoupon = true };

        Assert.NotNull(await Api(stripe).CreateBuildCodeAsync("key", default));

        Assert.Empty(stripe.Coupons);
    }

    [Fact]
    public async Task ST18_Req4_TheSameKeyGetsTheSameCode()
    {
        var api = Api(new FakeStripe());

        Assert.Equal(await api.CreateBuildCodeAsync("key", default), await api.CreateBuildCodeAsync("key", default));
    }

    [Fact]
    public async Task ST18_AC5_NoCodeWhenStripeDoesntAnswer() =>
        Assert.Null(await Api(new FakeStripe { Down = true }).CreateBuildCodeAsync("key", default));

    private static StripeApi Api(FakeStripe stripe) => new(
        new HttpClient(stripe) { BaseAddress = new Uri(StripeApi.BaseAddress) },
        new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["STRIPE_SECRET_KEY"] = FakeStripe.SecretKey }).Build(),
        NullLogger<StripeApi>.Instance);
}
