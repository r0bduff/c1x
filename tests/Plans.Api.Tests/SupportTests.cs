using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Configuration;
using Plans.Api.Support;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Plans.ToteWall;

namespace Plans.Api.Tests;

public class SupportTests
{
    private const string Endpoint = "/api/v1/support";
    private const string Visitor = "visitor@example.test";
    private const string Address = "203.0.113.7";
    private const string SupportAddress = "inbox@example.test";
    private const string Message = "<b>Can you help?</b> ✓";

    [Theory]
    [InlineData("question", null, "Question from the site", "None")]
    [InlineData("refund", FormPlan.Id, "Refund request: Form plan", "Form plan")]
    public async Task ST11_AC1_VerifiedPostSendsOnePlainTextEmailWithReplyTo(
        string topic, string? planId, string subject, string planName)
    {
        using var smtp = new TestSmtpServer(SupportAddress);
        var siteverify = new SiteverifyStub();
        using var app = CreateApi(siteverify, smtp);
        using var client = app.CreateClient();

        using var response = await Post(client, topic, planId);
        var result = await Http.Read(response, HttpStatusCode.Accepted);
        Assert.Equal("Sent. The reply comes from support@cutonce.build, usually within a couple of days.", result.Str("message"));

        var mail = await smtp.ReceiveAsync();
        var separator = mail.IndexOf("\n\n", StringComparison.Ordinal);
        Assert.True(separator >= 0);
        var headers = mail[..separator];
        Assert.Contains("Content-Type: text/plain", headers);
        Assert.Contains("Content-Transfer-Encoding: base64", headers);
        Assert.Contains($"To: {SupportAddress}", headers);
        Assert.Contains($"Reply-To: {Visitor}", headers);
        Assert.Contains($"Subject: {subject}", headers);
        var text = Encoding.UTF8.GetString(Convert.FromBase64String(mail[(separator + 2)..]));
        Assert.Contains($"Topic: {topic}", text);
        Assert.Contains($"Email: {Visitor}", text);
        Assert.Contains($"Plan: {planName}", text);
        Assert.Contains("Site version: 0.6.0-rc.1", text);
        Assert.Contains(Message, text);
        Assert.False(smtp.HasConnection);
        Assert.Equal(1, siteverify.Calls);
        Assert.Equal(Address, siteverify.LastAddress);
    }

    [Theory]
    [InlineData("token&value", "{\"success\":false}", HttpStatusCode.OK, 1)]
    [InlineData("token&value", "invalid JSON", HttpStatusCode.OK, 1)]
    [InlineData("token&value", "{\"success\":true}", HttpStatusCode.ServiceUnavailable, 1)]
    [InlineData(null, "{\"success\":true}", HttpStatusCode.OK, 0)]
    public async Task ST11_AC2_FailedOrMissingSpamCheckSendsNothing(
        string? token, string siteverifyBody, HttpStatusCode status, int expectedCalls)
    {
        using var smtp = new TestSmtpServer(SupportAddress);
        var siteverify = new SiteverifyStub(siteverifyBody, status);
        using var app = CreateApi(siteverify, smtp);
        using var client = app.CreateClient();

        using var response = await Post(client, token: token);
        var problem = await Http.Read(response, HttpStatusCode.BadRequest);
        Assert.Equal("The spam check didn't pass. Try again.", problem.Str("detail"));
        Assert.Equal(expectedCalls, siteverify.Calls);
        Assert.False(smtp.HasConnection);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(ToteWallV1.Id)]
    [InlineData("unknown-plan")]
    public async Task ST11_AC3_RefundRequiresAPaidPlan(string? planId)
    {
        var siteverify = new SiteverifyStub();
        using var app = CreateApi(siteverify);
        using var client = app.CreateClient();

        using var response = await Post(client, "refund", planId);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, siteverify.Calls);
    }

    [Theory]
    [InlineData("other", Visitor, null, 1)]
    [InlineData("question", "invalid-email", null, 1)]
    [InlineData("question", "josé@example.test", null, 1)]
    [InlineData("question", "visitor@example.test\u202c", null, 1)]
    [InlineData("question", Visitor, FormPlan.Id, 1)]
    [InlineData("question", Visitor, null, 0)]
    [InlineData("question", Visitor, null, 5001)]
    public async Task ST11_Req1_InvalidFieldsAreRejectedBeforeSiteverify(
        string topic, string email, string? planId, int messageLength)
    {
        var siteverify = new SiteverifyStub();
        using var app = CreateApi(siteverify);
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(Endpoint,
            new { topic, email, planId, message = new string('x', messageLength), turnstileToken = "token&value" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, siteverify.Calls);
    }

    [Fact]
    public async Task ST11_AC4_TheSixthPostFromOneAddressIsRateLimited()
    {
        var siteverify = new SiteverifyStub();
        using var app = CreateApi(siteverify);
        using var client = app.CreateClient();
        for (var i = 0; i < 5; i++)
        {
            using var accepted = await Post(client);
            Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        }

        using var rejected = await Post(client);
        await Http.AssertProblem(rejected, HttpStatusCode.TooManyRequests);
        Assert.Equal(5, siteverify.Calls);

        using var otherAddress = await Post(client, address: "203.0.113.8");
        Assert.Equal(HttpStatusCode.Accepted, otherAddress.StatusCode);
        Assert.Equal(6, siteverify.Calls);
        Assert.Equal("203.0.113.8", siteverify.LastAddress);
        Assert.Equal("public-key", (await client.GetJson($"{Endpoint}/config")).Str("turnstileSiteKey"));
    }

    [Fact]
    public async Task ST11_Req2_Req5_NoKeysSkipsVerificationAndPublishesAnEmptySiteKey()
    {
        var siteverify = new SiteverifyStub();
        using var app = CreateApi(siteverify, hasKeys: false);
        using var client = app.CreateClient();

        var config = await client.GetJson($"{Endpoint}/config");
        Assert.Equal("", config.Str("turnstileSiteKey"));
        using var response = await Post(client, token: null);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(0, siteverify.Calls);
    }

    private static WebApplicationFactory<Program> CreateApi(
        SiteverifyStub verifier, TestSmtpServer? smtp = null, bool hasKeys = true) =>
        new ApiFactory
        {
            Plans = [new FormPlan(), new ToteWallV1()],
            ShowUnreleased = true,
            Build = new BuildInfo("0.6.0-rc.1", "test", "2026-12-21T00:00:00Z"),
            Settings = new Dictionary<string, string>
            {
                ["SMTP_HOST"] = smtp is null ? "" : "127.0.0.1",
                ["SMTP_PORT"] = smtp?.Port.ToString(CultureInfo.InvariantCulture) ?? "",
                ["SMTP_USER"] = "",
                ["SMTP_PASSWORD"] = "",
                ["MAIL_FROM"] = "Cut Once Test <sender@example.test>",
                ["Support:To"] = SupportAddress,
                ["TURNSTILE_SECRET_KEY"] = hasKeys ? "test-secret" : "",
                ["TURNSTILE_SITE_KEY"] = hasKeys ? "public-key" : "",
            },
        }.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddHttpClient<TurnstileVerifier>().ConfigurePrimaryHttpMessageHandler(() => verifier)));

    private static async Task<HttpResponseMessage> Post(
        HttpClient client, string topic = "question", string? planId = null, string? token = "token&value",
        string address = Address)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = JsonContent.Create(new { topic, email = Visitor, planId, message = Message, turnstileToken = token }),
        };
        request.Headers.Add(ConfigureRateLimit.ClientIpHeader, address);
        return await client.SendAsync(request);
    }

    private sealed class SiteverifyStub(string body = "{\"success\":true}", HttpStatusCode status = HttpStatusCode.OK)
        : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public string? LastAddress { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://challenges.cloudflare.com/turnstile/v0/siteverify", request.RequestUri!.AbsoluteUri);
            var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(cancellationToken));
            Assert.Equal("test-secret", form["secret"].ToString());
            Assert.Equal("token&value", form["response"].ToString());
            LastAddress = form["remoteip"].ToString();
            return new HttpResponseMessage(status) { Content = new StringContent(body) };
        }
    }
}
