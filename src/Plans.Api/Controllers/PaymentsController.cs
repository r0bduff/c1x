using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Api.Email;
using Plans.Api.Payments;
using Plans.Core.Engine;
using Plans.Data.Accounts;

namespace Plans.Api.Controllers;

/// <summary>Checkout, Stripe's webhook and the claim on return (EP-Paid-Plans/ST-02).</summary>
[ApiController]
[Route("api/v1")]
public sealed partial class PaymentsController(
    IPlanCatalog catalog, StripeApi stripe, People people, Purchases purchases, Links links, Devices devices,
    EmailSender emailSender, IConfiguration configuration, TimeProvider clock, ILogger<PaymentsController> logger)
    : ControllerBase
{
    /// <summary>Stripe's limit on one metadata value.</summary>
    private const int MaxQueryLength = 500;

    private static readonly TimeSpan ClaimWindow = TimeSpan.FromHours(24);

    [HttpPost("plans/{id}/checkout")]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.CheckoutPolicy)]
    [ProducesResponseType<CheckoutDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    public async Task<ActionResult<CheckoutDto>> Checkout(string id, CheckoutRequest request)
    {
        // UAT serves unreleased plans too (CR-20), so released is asked here as well.
        if (catalog.Get(id) is not { Identity: { IsReleased: true, Access: PlanAccess.Paid } identity })
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "No plan for sale",
                detail: "There is no plan for sale at this address.");

        if (await devices.OwnsAsync(Request.DeviceKey(), id))
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Already yours",
                detail: "This device already owns the plan.");

        if (!stripe.HasKey || configuration.SiteUrl() is not { } siteUrl)
        {
            logger.LogError("Set STRIPE_SECRET_KEY and SITE_URL to sell plans.");
            return Unavailable();
        }

        // A session_id left from an earlier visit would shadow the new one.
        var query = string.Join('&', (request.Query ?? "").TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(part => !part.StartsWith("session_id=", StringComparison.Ordinal)));
        if (query.Length > MaxQueryLength || !QueryText().IsMatch(query))
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Bad query",
                detail: "The query isn't a plan page's address query.");

        var page = $"{siteUrl.GetLeftPart(UriPartial.Authority)}/{identity.Id}";
        var success = $"{page}?{(query.Length == 0 ? "" : query + "&")}session_id={{CHECKOUT_SESSION_ID}}";
        var url = await stripe.CreateCheckoutAsync(identity.Id, identity.Name, identity.PriceNowCents!.Value, query,
            success, query.Length == 0 ? page : $"{page}?{query}", HttpContext.RequestAborted);

        return url is null
            ? Problem(statusCode: StatusCodes.Status502BadGateway, title: "Checkout didn't open",
                detail: "The checkout didn't open. Try again in a moment.")
            : Ok(new CheckoutDto(url));
    }

    // Left out of the OpenAPI document: only Stripe calls it.
    [HttpPost("stripe/webhook")]
    [ApiExplorerSettings(IgnoreApi = true)]
    [RequestSizeLimit(256 * 1024)]
    public async Task<IActionResult> Webhook()
    {
        var secret = configuration["STRIPE_WEBHOOK_SECRET"]?.Trim();
        if (string.IsNullOrEmpty(secret))
            return Unavailable();

        using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, HttpContext.RequestAborted);
        var body = buffer.ToArray();
        if (!StripeApi.IsSigned(body, Request.Headers["Stripe-Signature"], secret, clock.GetUtcNow()))
            return BadRequest();

        using var json = JsonDocument.Parse(body);
        var subject = json.RootElement.GetProperty("data").GetProperty("object");
        return StripeApi.Text(json.RootElement, "type") switch
        {
            "checkout.session.completed" or "checkout.session.async_payment_succeeded" => await Completed(subject),
            "checkout.session.async_payment_failed" => await Failed(subject),
            "charge.refunded" => await Refunded(subject),
            _ => Ok(),
        };
    }

    [HttpPost("purchases/claim")]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.ClaimPolicy)]
    [ProducesResponseType<ClaimDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<ActionResult<ClaimDto>> Claim(ClaimRequest request)
    {
        if (request.SessionId is not { } sessionId || !SessionId().IsMatch(sessionId))
            return NoPurchase();

        if (await purchases.FindAsync(sessionId) is not { } purchase)
            return await IsAwaitingStripe(sessionId) ? Accepted() : NoPurchase();

        // No person means they asked to be deleted (PA-D21).
        if (purchase.RefundedAt is not null || purchase.PaymentFailedAt is not null || purchase.PersonId is null
            || clock.GetUtcNow() - purchase.CreatedAt >= ClaimWindow)
            return NoPurchase();

        var newKey = await purchases.GrantAsync(purchase.Id, Request.DeviceKey());
        logger.LogInformation("Purchase {OrderNumber} claimed.", purchase.OrderNumber);
        return Ok(new ClaimDto(purchase.PlanId, purchase.OrderNumber, newKey));
    }

    /// <summary>
    /// A recent checkout of ours that the webhook hasn't recorded yet. Stripe not answering counts too: the page
    /// can try again.
    /// </summary>
    private async Task<bool> IsAwaitingStripe(string sessionId)
    {
        if (!stripe.HasKey)
            return false;

        var (body, missing) = await stripe.GetSessionAsync(sessionId, HttpContext.RequestAborted);
        if (body is not { } session)
            return !missing;

        return PlanOf(session) is not null && StripeApi.Text(session, "status") != "expired"
            && clock.GetUtcNow() - DateTimeOffset.FromUnixTimeSeconds(session.GetProperty("created").GetInt64()) < ClaimWindow;
    }

    private async Task<IActionResult> Completed(JsonElement session)
    {
        // A session without our plan id isn't from this site's checkout.
        // "no_payment_required" is a promotion code that took the price to nothing (PA-D25); "unpaid" is a slow
        // payment still clearing, which opens the plan at once (PA-D28).
        if (StripeApi.Text(session, "payment_status") is not ("paid" or "no_payment_required" or "unpaid")
            || PlanOf(session) is not { } planId)
            return Ok();

        if (configuration.SiteUrl() is not { } siteUrl)
        {
            logger.LogError("Set SITE_URL to record purchases.");
            return Unavailable(); // Stripe tries again.
        }

        // Before the person: a payment that clears days later must not bring back a deleted buyer (PA-D21).
        var sessionId = session.GetProperty("id").GetString()!;
        if (await purchases.FindAsync(sessionId) is not null)
            return Ok();

        var email = session.TryGetProperty("customer_details", out var customer) ? StripeApi.Text(customer, "email") : null;
        email ??= StripeApi.Text(session, "customer_email");
        if (await people.FindOrCreateAsync(email) is not { } person)
        {
            // The buyer checked out, so fail loudly: Stripe retries and shows the failure in its dashboard.
            logger.LogError("A completed checkout for {PlanId} has no usable email.", planId);
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Purchase not recorded");
        }

        var recorded = await purchases.RecordAsync(person, sessionId, planId, email!,
            session.GetProperty("amount_total").GetInt32(), session.GetProperty("currency").GetString()!, siteUrl);
        if (recorded is var (purchase, link))
        {
            var name = catalog.Get(planId)?.Identity.Name ?? planId;
            emailSender.SendAfterResponse(Response, person, EmailTemplates.Purchase(new(name, purchase.OrderNumber, link)));
            logger.LogInformation("Purchase {OrderNumber} recorded.", purchase.OrderNumber);
        }

        return Ok();
    }

    /// <summary>A slow payment didn't clear: the plan locks again and the buyer gets one email (PA-D28).</summary>
    private async Task<IActionResult> Failed(JsonElement session)
    {
        if (PlanOf(session) is null)
            return Ok();

        // Failed before the completed event landed: answer with a failure, so Stripe sends this again.
        if (configuration.SiteUrl() is not { } siteUrl
            || await purchases.FindAsync(session.GetProperty("id").GetString()!) is not { } purchase)
            return Unavailable();

        // Read first: once the purchase is closed, a retry sends nothing. A deleted person gets no email (PA-D21).
        var person = purchase.PersonId is { } personId ? await people.FindAsync(personId) : null;
        if (!await links.FailPurchaseAsync(purchase.Id))
            return Ok();

        logger.LogInformation("Purchase {OrderNumber} closed: its payment failed.", purchase.OrderNumber);
        if (person is not null)
        {
            var name = catalog.Get(purchase.PlanId)?.Identity.Name ?? purchase.PlanId;
            emailSender.SendAfterResponse(Response, person, EmailTemplates.PaymentFailed(
                new(name, purchase.OrderNumber, new Uri(siteUrl, $"/{purchase.PlanId}")),
                await purchases.OpenOrderAsync(person.Id, purchase.PlanId)));
        }

        return Ok();
    }

    private async Task<IActionResult> Refunded(JsonElement charge)
    {
        // "refunded" is true only when the whole amount has gone back (PA-D9).
        if (!charge.TryGetProperty("refunded", out var whole) || whole.ValueKind != JsonValueKind.True
            || StripeApi.Text(charge, "payment_intent") is not { } paymentIntent)
            return Ok();

        if (!stripe.HasKey)
            return Unavailable();

        // The charge doesn't name its session. Stripe gives a webhook little time, so don't wait long.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1.5));
        if (await stripe.FindSessionsAsync(paymentIntent, timeout.Token) is not { } sessions)
            return Unavailable();

        var session = sessions.EnumerateArray().FirstOrDefault();
        if (PlanOf(session) is null)
            return Ok();

        // Refunded before the paid event landed: answer with a failure, so Stripe sends this again.
        if (await purchases.FindAsync(session.GetProperty("id").GetString()!) is not { } purchase)
            return Unavailable();

        await links.RefundPurchaseAsync(purchase.Id);
        logger.LogInformation("Purchase {OrderNumber} refunded.", purchase.OrderNumber);
        return Ok();
    }

    private static string? PlanOf(JsonElement session) =>
        session.ValueKind == JsonValueKind.Object && session.TryGetProperty("metadata", out var metadata)
            ? StripeApi.Text(metadata, "planId")
            : null;

    private ObjectResult Unavailable() => Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
        title: "Payments unavailable", detail: "Payments aren't available right now.");

    private ObjectResult NoPurchase() => Problem(statusCode: StatusCodes.Status404NotFound,
        title: "No purchase", detail: "There is no purchase to claim.");

    [GeneratedRegex(@"^[A-Za-z0-9\-._~%!$&'()*+,;=:@/?\[\]]*\z")]
    private static partial Regex QueryText();

    [GeneratedRegex(@"^cs_[A-Za-z0-9_]{1,200}\z")]
    private static partial Regex SessionId();
}
