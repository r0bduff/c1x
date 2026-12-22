using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Plans.Api.Payments;

/// <summary>
/// The three things C1X asks of Stripe (EP-Paid-Plans/ST-02), over its REST API: create a Managed Payments
/// Checkout Session, read sessions back, and check a webhook's signature.
/// </summary>
public sealed class StripeApi(HttpClient http, IConfiguration configuration, ILogger<StripeApi> logger)
{
    public const string BaseAddress = "https://api.stripe.com/";

    /// <summary>The oldest version Managed Payments accepts.</summary>
    public const string Version = "2025-03-31.basil";

    /// <summary>Digital news or documents, downloadable, permanent rights: every plan is this one kind of good.</summary>
    public const string TaxCode = "txcd_10503000";

    private static readonly TimeSpan SignatureTolerance = TimeSpan.FromMinutes(5);

    private readonly string? secretKey = configuration["STRIPE_SECRET_KEY"]?.Trim();

    public bool HasKey => !string.IsNullOrEmpty(secretKey);

    /// <summary>The hosted checkout address for one plan, or null when Stripe refuses or can't be reached.</summary>
    public async Task<string?> CreateCheckoutAsync(
        string planId, string planName, int priceCents, string query, string successUrl, string cancelUrl,
        CancellationToken cancellationToken)
    {
        var form = new Dictionary<string, string>
        {
            ["mode"] = "payment",
            ["managed_payments[enabled]"] = "true",
            ["allow_promotion_codes"] = "true",
            ["line_items[0][quantity]"] = "1",
            ["line_items[0][price_data][currency]"] = "usd",
            ["line_items[0][price_data][unit_amount]"] = priceCents.ToString(CultureInfo.InvariantCulture),
            ["line_items[0][price_data][product_data][name]"] = planName,
            ["line_items[0][price_data][product_data][tax_code]"] = TaxCode,
            ["metadata[planId]"] = planId,
            ["success_url"] = successUrl,
            ["cancel_url"] = cancelUrl,
        };
        if (query.Length > 0)
            form["metadata[query]"] = query;
        var session = await SendAsync(HttpMethod.Post, "v1/checkout/sessions", new FormUrlEncodedContent(form), cancellationToken);
        return session.Body?.GetProperty("url").GetString();
    }

    /// <summary>The session with this id; <c>Missing</c> when Stripe has none, neither when it didn't answer.</summary>
    public Task<(JsonElement? Body, bool Missing)> GetSessionAsync(string sessionId, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Get, $"v1/checkout/sessions/{Uri.EscapeDataString(sessionId)}", null, cancellationToken);

    /// <summary>The list of sessions that made this payment (none or one), or null when Stripe didn't answer.</summary>
    public async Task<JsonElement?> FindSessionsAsync(string paymentIntent, CancellationToken cancellationToken) =>
        (await SendAsync(HttpMethod.Get,
            $"v1/checkout/sessions?limit=1&payment_intent={Uri.EscapeDataString(paymentIntent)}", null, cancellationToken))
        .Body?.GetProperty("data");

    private async Task<(JsonElement? Body, bool Missing)> SendAsync(
        HttpMethod method, string path, HttpContent? content, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
        request.Headers.Add("Stripe-Version", Version);
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (response.IsSuccessStatusCode)
                return (body.RootElement.Clone(), false);

            // Only Stripe's short codes: its messages can quote a key or an address.
            var error = body.RootElement.TryGetProperty("error", out var e) ? e : default;
            logger.LogError("Stripe answered {Status} ({Type}, {Code}, {Param}).", (int)response.StatusCode,
                Text(error, "type"), Text(error, "code"), Text(error, "param"));
            return (null, response.StatusCode == HttpStatusCode.NotFound);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError("Stripe didn't answer: {Error}.", e.GetType().Name);
            return (null, false);
        }
    }

    /// <summary>A string property, or null when the element isn't an object or has no such string.</summary>
    public static string? Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    /// <summary>
    /// Stripe's <c>Stripe-Signature</c> scheme: HMAC-SHA256 of "timestamp.body" under the endpoint's secret, with
    /// the timestamp no more than five minutes from now.
    /// </summary>
    public static bool IsSigned(byte[] body, string? header, string secret, DateTimeOffset now)
    {
        var fields = (header ?? "").Split(',').Select(f => f.Split('=', 2)).Where(f => f.Length == 2).ToArray();
        var timestamp = fields.FirstOrDefault(f => f[0] == "t")?[1];
        if (!long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            || Math.Abs(now.ToUnixTimeSeconds() - seconds) > SignatureTolerance.TotalSeconds)
            return false;

        byte[] signed = [.. Encoding.ASCII.GetBytes(timestamp + "."), .. body];
        var expected = Encoding.ASCII.GetBytes(Convert.ToHexStringLower(
            HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed)));
        return fields.Any(f => f[0] == "v1"
            && CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(f[1])));
    }
}
