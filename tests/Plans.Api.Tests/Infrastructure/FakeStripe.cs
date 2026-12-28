using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace Plans.Api.Tests.Infrastructure;

/// <summary>
/// Stripe's API and webhook signing, for tests (EP-Paid-Plans/ST-02): remembers the sessions it was asked to
/// create and holds at most one to read back.
/// </summary>
public sealed class FakeStripe : HttpMessageHandler
{
    public const string SiteUrl = "https://cutonce.example";
    public const string SecretKey = "sk_test_double";
    public const string WebhookSecret = "whsec_double";
    public const string SessionId = "cs_test_abc123";
    public const string PaymentIntent = "pi_abc123";
    public const string CheckoutUrl = "https://checkout.stripe.example/c/pay/cs_test_abc123";

    public List<Dictionary<string, string>> Created { get; } = [];

    /// <summary>The coupons made, and whether Stripe has the one build codes hang from (EP-Site-Shell/ST-18).</summary>
    public List<Dictionary<string, string>> Coupons { get; } = [];

    public bool HasCoupon { get; set; }

    /// <summary>Every promotion code request, and the codes made: one per idempotency key.</summary>
    public List<Dictionary<string, string>> CodeRequests { get; } = [];

    public Dictionary<string, string> Codes { get; } = [];

    public (string Version, string Authorization) Headers { get; private set; }

    /// <summary>The JSON of the session with <see cref="SessionId"/>; null when Stripe has none.</summary>
    public string? Session { get; set; }

    /// <summary>What every session's lines answer: the plans bought and what each cost after any discount.</summary>
    public (string PlanId, int AmountCents)[] Lines { get; set; } = [("test-shelf", 750)];

    /// <summary>Stripe can't be reached.</summary>
    public bool Down { get; set; }

    public static string Sign(string body, DateTimeOffset? at = null, string secret = WebhookSecret)
    {
        var time = (at ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{time}.{body}"));
        return $"t={time},v1={Convert.ToHexStringLower(hash)}";
    }

    /// <summary>Posts an event to the webhook; a null signature sends no header.</summary>
    public static Task<HttpResponseMessage> Send(HttpClient client, string body, string? signature)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/stripe/webhook")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        if (signature is not null)
            request.Headers.Add("Stripe-Signature", signature);
        return client.SendAsync(request);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Down)
            throw new HttpRequestException("down");

        Headers = (request.Headers.GetValues("Stripe-Version").Single(), request.Headers.Authorization!.ToString());
        var path = request.RequestUri!.AbsolutePath;
        if (request.Method == HttpMethod.Post)
        {
            var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(cancellationToken))
                .ToDictionary(p => p.Key, p => p.Value.ToString());
            if (path == "/v1/coupons")
            {
                Coupons.Add(form);
                HasCoupon = true;
                return Json(HttpStatusCode.OK, """{"id":"show-us-your-build-50"}""");
            }

            if (path == "/v1/promotion_codes")
            {
                if (!HasCoupon)
                    return Json(HttpStatusCode.BadRequest, """{"error":{"type":"invalid_request_error","code":"resource_missing"}}""");
                CodeRequests.Add(form);
                var key = request.Headers.GetValues("Idempotency-Key").Single();
                Codes.TryAdd(key, $"BUILDCODE{Codes.Count + 1}");
                return Json(HttpStatusCode.OK, $$"""{"code":"{{Codes[key]}}"}""");
            }

            Created.Add(form);
            return Json(HttpStatusCode.OK, $$"""{"url":"{{CheckoutUrl}}"}""");
        }

        if (path == "/v1/coupons/show-us-your-build-50" && HasCoupon)
            return Json(HttpStatusCode.OK, """{"id":"show-us-your-build-50"}""");

        // The list by payment intent, which is how a refunded charge finds its session.
        if (path == "/v1/checkout/sessions" && request.RequestUri.Query.Contains("payment_intent=" + PaymentIntent))
            return Json(HttpStatusCode.OK, "{\"data\":[" + Session + "]}");

        if (path.EndsWith("/line_items", StringComparison.Ordinal))
            return Json(HttpStatusCode.OK, JsonSerializer.Serialize(new
            {
                data = Lines.Select(line => new
                {
                    amount_subtotal = line.AmountCents,
                    amount_discount = 0,
                    amount_total = line.AmountCents,
                    price = new { product = new { metadata = new { planId = line.PlanId } } },
                }),
            }));

        return Session is not null && path == "/v1/checkout/sessions/" + SessionId
            ? Json(HttpStatusCode.OK, Session)
            : Json(HttpStatusCode.NotFound, """{"error":{"type":"invalid_request_error","code":"resource_missing"}}""");
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
}
