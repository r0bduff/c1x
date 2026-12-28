using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Plans.Core.Engine;

namespace Plans.Api.Payments;

/// <summary>One line of a session, in cents: the list price, the code's share off it and what was charged.</summary>
public sealed record SessionLine(string PlanId, int ListCents, int DiscountCents, int AmountCents);

/// <summary>
/// What C1X asks of Stripe, over its REST API: create a Managed Payments Checkout Session, read sessions back and
/// check a webhook's signature (EP-Paid-Plans/ST-02), and make a promotion code (EP-Site-Shell/ST-18).
/// </summary>
public sealed class StripeApi(HttpClient http, IConfiguration configuration, ILogger<StripeApi> logger)
{
    public const string BaseAddress = "https://api.stripe.com/";

    /// <summary>The oldest version Managed Payments accepts.</summary>
    public const string Version = "2025-03-31.basil";

    /// <summary>Digital news or documents, downloadable, permanent rights: every plan is this one kind of good.</summary>
    public const string TaxCode = "txcd_10503000";

    /// <summary>The coupon behind every build code (EP-Site-Shell/ST-18 Req 2).</summary>
    public const string BuildCoupon = "show-us-your-build-50";

    private static readonly TimeSpan SignatureTolerance = TimeSpan.FromMinutes(5);

    private readonly string? secretKey = configuration["STRIPE_SECRET_KEY"]?.Trim();

    public bool HasKey => !string.IsNullOrEmpty(secretKey);

    /// <summary>The hosted checkout address for these plans, a line each, or null when Stripe refuses or can't be reached.</summary>
    public async Task<string?> CreateCheckoutAsync(
        IReadOnlyList<PlanIdentity> plans, string successUrl, string cancelUrl, CancellationToken cancellationToken)
    {
        var form = new Dictionary<string, string>
        {
            ["mode"] = "payment",
            ["managed_payments[enabled]"] = "true",
            ["allow_promotion_codes"] = "true",
            ["metadata[planIds]"] = string.Join(',', plans.Select(p => p.Id)),
            ["success_url"] = successUrl,
            ["cancel_url"] = cancelUrl,
        };
        for (var i = 0; i < plans.Count; i++)
        {
            form[$"line_items[{i}][quantity]"] = "1";
            form[$"line_items[{i}][price_data][currency]"] = "usd";
            form[$"line_items[{i}][price_data][unit_amount]"] = plans[i].PriceNowCents!.Value.ToString(CultureInfo.InvariantCulture);
            form[$"line_items[{i}][price_data][product_data][name]"] = plans[i].Name;
            form[$"line_items[{i}][price_data][product_data][tax_code]"] = TaxCode;
            // Read back by GetPlansAsync: the session's own metadata can't say which line is which plan.
            form[$"line_items[{i}][price_data][product_data][metadata][planId]"] = plans[i].Id;
        }

        var session = await SendAsync(HttpMethod.Post, "v1/checkout/sessions", new FormUrlEncodedContent(form), cancellationToken);
        return session.Body?.GetProperty("url").GetString();
    }

    /// <summary>The session with this id; <c>Missing</c> when Stripe has none, neither when it didn't answer.</summary>
    public Task<(JsonElement? Body, bool Missing)> GetSessionAsync(string sessionId, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Get, $"v1/checkout/sessions/{Uri.EscapeDataString(sessionId)}", null, cancellationToken);

    /// <summary>The plans a session sold and what each cost, or null when Stripe didn't answer.</summary>
    public async Task<IReadOnlyList<SessionLine>?> GetPlansAsync(
        string sessionId, CancellationToken cancellationToken)
    {
        // A session lists only its first 10 lines itself, so this asks for them on their own.
        var lines = await SendAsync(HttpMethod.Get,
            $"v1/checkout/sessions/{Uri.EscapeDataString(sessionId)}/line_items?limit=100&expand[]=data.price.product",
            null, cancellationToken);
        return lines.Body is not { } body ? null :
        [
            .. body.GetProperty("data").EnumerateArray().Select(line => new SessionLine(
                line.GetProperty("price").GetProperty("product").GetProperty("metadata").GetProperty("planId").GetString()!,
                line.GetProperty("amount_subtotal").GetInt32(),
                line.GetProperty("amount_discount").GetInt32(),
                line.GetProperty("amount_total").GetInt32())),
        ];
    }

    /// <summary>The list of sessions that made this payment (none or one), or null when Stripe didn't answer.</summary>
    public async Task<JsonElement?> FindSessionsAsync(string paymentIntent, CancellationToken cancellationToken) =>
        (await SendAsync(HttpMethod.Get,
            $"v1/checkout/sessions?limit=1&payment_intent={Uri.EscapeDataString(paymentIntent)}", null, cancellationToken))
        .Body?.GetProperty("data");

    /// <summary>
    /// A new code for 50% off one purchase, usable once, or null when Stripe refuses or can't be reached. The same
    /// <paramref name="idempotencyKey"/> gets the same code (Stripe remembers it for at least a day).
    /// </summary>
    public async Task<string?> CreateBuildCodeAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        // First, not after a refusal: Stripe would repeat that refusal for the same key.
        if (!await HasBuildCouponAsync(cancellationToken))
            return null;

        // "coupon" is this Version's name for it; from 2025-09-30 Stripe wants promotion[coupon].
        var form = new Dictionary<string, string> { ["coupon"] = BuildCoupon, ["max_redemptions"] = "1" };
        var code = await SendAsync(HttpMethod.Post, "v1/promotion_codes", new FormUrlEncodedContent(form),
            cancellationToken, idempotencyKey);
        return code.Body?.GetProperty("code").GetString();
    }

    /// <summary>True once the coupon is there; makes it when Stripe has none.</summary>
    private async Task<bool> HasBuildCouponAsync(CancellationToken cancellationToken)
    {
        const string path = "v1/coupons/" + BuildCoupon;
        var (found, missing) = await SendAsync(HttpMethod.Get, path, null, cancellationToken);
        if (!missing)
            return found is not null;

        var form = new Dictionary<string, string>
        {
            ["id"] = BuildCoupon,
            ["name"] = "Build photos, 50% off",
            ["percent_off"] = "50",
            ["duration"] = "once",
        };
        var made = await SendAsync(HttpMethod.Post, "v1/coupons", new FormUrlEncodedContent(form), cancellationToken);
        // Refused because another send made it first? Then it is there now.
        return made.Body is not null || (await SendAsync(HttpMethod.Get, path, null, cancellationToken)).Body is not null;
    }

    private async Task<(JsonElement? Body, bool Missing)> SendAsync(
        HttpMethod method, string path, HttpContent? content, CancellationToken cancellationToken, string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
        request.Headers.Add("Stripe-Version", Version);
        if (idempotencyKey is not null)
            request.Headers.Add("Idempotency-Key", idempotencyKey);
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
