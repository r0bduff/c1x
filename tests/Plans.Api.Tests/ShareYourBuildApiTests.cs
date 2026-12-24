using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Email;
using Plans.Api.Support;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Plans.ToteWall;

namespace Plans.Api.Tests;

/// <summary>The share-your-build answers that never reach the database. The rest: <c>ShareYourBuildTests</c>.</summary>
public sealed class ShareYourBuildApiTests
{
    private const string Endpoint = "/api/v1/share-your-build";

    [Theory]
    [InlineData(null)]
    [InlineData("unknown")]
    public async Task ST16_AC3_NoDeviceKeyOrAnUnknownOneGetsNothingAndIs403(string? deviceKey)
    {
        using var smtp = new TestSmtpServer();
        using var app = CreateApi(smtp);
        using var client = app.CreateClient();
        if (deviceKey is not null)
            client.DefaultRequestHeaders.Add("X-Device-Key", deviceKey);

        Assert.Empty((await client.GetJson(Endpoint)).Items("plans"));

        using var response = await client.PostAsync(Endpoint, ShareForm.Valid().Content());
        var problem = await Http.Read(response, HttpStatusCode.Forbidden);
        Assert.Equal("We can't find that plan on this device. Get your plans back first, then try again.",
            problem.Str("detail"));
        Assert.False(smtp.HasConnection);
    }

    [Theory]
    [InlineData("no photo", "Add 1 to 3 photos.")]
    [InlineData("four photos", "Add 1 to 3 photos.")]
    [InlineData("over 3 MB", "Each photo must be 3 MB or smaller.")]
    [InlineData("png", "Each photo must be a JPEG.")]
    [InlineData("text", "Each photo must be a JPEG.")]
    public async Task ST16_AC5_WrongPhotosAre400AndNothingIsSent(string what, string sentence)
    {
        var form = ShareForm.Valid();
        form.Photos = what switch
        {
            "no photo" => [],
            "four photos" => [ShareForm.Jpeg(), ShareForm.Jpeg(), ShareForm.Jpeg(), ShareForm.Jpeg()],
            "over 3 MB" => [ShareForm.Jpeg(3 * 1024 * 1024 + 1)],
            "png" => [ShareForm.Jpeg(), [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
            _ => ["not a photo"u8.ToArray()],
        };

        await AssertRefused(form, sentence);
    }

    [Fact]
    public async Task ST16_AC5_ARequestOver10MBIs413()
    {
        using var smtp = new TestSmtpServer();
        using var app = CreateApi(smtp);
        using var client = app.CreateClient();
        var form = ShareForm.Valid();
        form.Photos = [.. Enumerable.Range(0, 4).Select(_ => ShareForm.Jpeg(3 * 1024 * 1024))];
        using var content = form.Content();
        Assert.True(content.Headers.ContentLength > 10 * 1024 * 1024);

        using var response = await client.PostAsync(Endpoint, content);

        await Http.AssertProblem(response, HttpStatusCode.RequestEntityTooLarge);
        Assert.False(smtp.HasConnection);
    }

    [Theory]
    [InlineData("mine", null, "Tick that you took these photos and they're yours to share.")]
    [InlineData("mayShow", "false", "Tick that Cut Once can show your photos, name and review.")]
    [InlineData("rating", "0", "Choose a rating from 1 to 5 stars.")]
    [InlineData("rating", "6", "Choose a rating from 1 to 5 stars.")]
    [InlineData("rating", "five", "Choose a rating from 1 to 5 stars.")]
    [InlineData("story", "", "Tell us about your build in 1 to 5,000 characters.")]
    [InlineData("displayName", " ", "Enter a name to show, up to 60 characters.")]
    [InlineData("planId", null, "Choose which plan you built.")]
    public async Task ST16_AC6_AWrongFieldIs400AndNothingIsSent(string field, string? value, string sentence)
    {
        var form = ShareForm.Valid();
        form.Fields[field] = value;

        await AssertRefused(form, sentence);
    }

    [Theory]
    [InlineData("story", 5001)]
    [InlineData("displayName", 61)]
    [InlineData("place", 101)]
    [InlineData("handle", 101)]
    public async Task ST16_Req4_ATooLongFieldIs400(string field, int length)
    {
        var form = ShareForm.Valid();
        form.Fields[field] = new string('x', length);
        using var app = CreateApi();
        using var client = app.CreateClient();

        using var response = await client.PostAsync(Endpoint, form.Content());

        await Http.AssertProblem(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ST16_AC6_AFailedSpamCheckIs400AndNothingIsSent()
    {
        using var smtp = new TestSmtpServer();
        using var app = CreateApi(smtp, spamCheckPasses: false);
        using var client = app.CreateClient();

        using var response = await client.PostAsync(Endpoint, ShareForm.Valid().Content());

        var problem = await Http.Read(response, HttpStatusCode.BadRequest);
        Assert.Equal("The spam check didn't pass. Try again.", problem.Str("detail"));
        Assert.False(smtp.HasConnection);
    }

    [Fact]
    public async Task ST16_AC10_TheSixthPostIs429AndTheSupportFormStillAnswers()
    {
        using var app = CreateApi();
        using var client = app.CreateClient();
        for (var i = 0; i < 5; i++)
        {
            using var counted = await client.PostAsync(Endpoint, ShareForm.Valid().Content());
            Assert.Equal(HttpStatusCode.Forbidden, counted.StatusCode);
        }

        using var sixth = await client.PostAsync(Endpoint, ShareForm.Valid().Content());
        await Http.AssertProblem(sixth, HttpStatusCode.TooManyRequests);

        // No email service here, so the support form's answer is its 503, not a 429.
        using var support = await client.PostAsJsonAsync("/api/v1/support",
            new { topic = "question", email = "visitor@example.test", message = "Hello", turnstileToken = "token" });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, support.StatusCode);
    }

    [Fact]
    public async Task ST16_AC11_WithOnlyTheToteWallGetIsEmptyAndPostIs404()
    {
        using var app = new ApiFactory { Plans = [new ToteWallV1()] };
        using var client = app.CreateClient();

        Assert.Empty((await client.GetJson(Endpoint)).Items("plans"));
        using var response = await client.PostAsync(Endpoint, ShareForm.Valid().Content());
        await Http.AssertProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ST16_Req5_TheSenderAttachesEveryFileUnchanged()
    {
        using var smtp = new TestSmtpServer();
        using var app = CreateApi(smtp);
        byte[][] photos = [ShareForm.Jpeg(mark: 1), ShareForm.Jpeg(mark: 2), ShareForm.Jpeg(mark: 3)];
        var email = new EmailContent("Subject", "Text •\n\nsecond line", null,
            [.. photos.Select((bytes, i) => new EmailAttachment($"build-{i + 1}.jpg", "image/jpeg", bytes))]);

        var receiving = smtp.ReceiveAsync();
        Assert.True(await app.Services.GetRequiredService<EmailSender>()
            .TrySendAsync("buyer@example.test", email, "builder@example.test"));
        var mail = await receiving;

        Assert.Equal(photos, ShareForm.Attached(mail));
        Assert.Contains("build-3.jpg", mail);
        Assert.Equal("Text •\n\nsecond line", TestSmtpServer.ReadPart(mail, "plain"));
    }

    private static async Task AssertRefused(ShareForm form, string sentence)
    {
        using var smtp = new TestSmtpServer();
        using var app = CreateApi(smtp);
        using var client = app.CreateClient();

        using var response = await client.PostAsync(Endpoint, form.Content());

        var problem = await Http.Read(response, HttpStatusCode.BadRequest);
        Assert.Equal(sentence, problem.Str("detail"));
        Assert.False(smtp.HasConnection);
    }

    /// <summary>A free tote wall and a paid plan, so there is something to spend a code on.</summary>
    private static WebApplicationFactory<Program> CreateApi(TestSmtpServer? smtp = null, bool spamCheckPasses = true) =>
        new ApiFactory
        {
            Plans = [new FormPlan(), new ToteWallV1()],
            ShowUnreleased = true,
            Settings = new Dictionary<string, string>
            {
                ["SMTP_HOST"] = smtp is null ? "" : "127.0.0.1",
                ["SMTP_PORT"] = smtp?.Port.ToString(CultureInfo.InvariantCulture) ?? "",
                ["SMTP_USER"] = "",
                ["SMTP_PASSWORD"] = "",
                ["MAIL_FROM"] = "Cut Once Test <sender@example.test>",
                ["Support:To"] = "inbox@example.test",
                ["TURNSTILE_SECRET_KEY"] = "test-secret",
            },
        }.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddHttpClient<TurnstileVerifier>()
                .ConfigurePrimaryHttpMessageHandler(() => new Siteverify(spamCheckPasses))));

    private sealed class Siteverify(bool passes) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(passes ? "{\"success\":true}" : "{\"success\":false}"),
            });
    }
}
