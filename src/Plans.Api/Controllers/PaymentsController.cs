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
    private static readonly TimeSpan ClaimWindow = TimeSpan.FromHours(24);

    [HttpPost("checkout")]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.CheckoutPolicy)]
    [ProducesResponseType<CheckoutDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    public async Task<ActionResult<CheckoutDto>> Checkout(CheckoutRequest request)
    {
        // Stripe takes 100 lines; the catalog holds far fewer plans.
        if (request.PlanIds?.OfType<string>().Distinct().ToArray() is not { Length: > 0 and <= 100 } ids)
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "No plans", detail: "Send the plans to buy.");

        // UAT serves unreleased plans too (CR-20), so released is asked here as well.
        var plans = ids.Select(id => catalog.Get(id)?.Identity)
            .OfType<PlanIdentity>().Where(p => p is { IsReleased: true, Access: PlanAccess.Paid }).ToList();
        foreach (var plan in plans.ToArray())
            if (await devices.OwnsAsync(Request.DeviceKey(), plan.Id))
                plans.Remove(plan);

        // Any refused plan stops the checkout: the buyer sees the cart change before paying (PA-D34).
        if (ids.Except(plans.Select(p => p.Id)).ToArray() is { Length: > 0 } refused)
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Not for sale",
                detail: "Some plans are already owned or not for sale.",
                extensions: new Dictionary<string, object?> { ["planIds"] = refused });

        if (!stripe.HasKey || configuration.SiteUrl() is not { } siteUrl)
        {
            logger.LogError("Set STRIPE_SECRET_KEY and SITE_URL to sell plans.");
            return Unavailable();
        }

        var page = $"{siteUrl.GetLeftPart(UriPartial.Authority)}/plans";
        var url = await stripe.CreateCheckoutAsync(plans, page + "?session_id={CHECKOUT_SESSION_ID}", page, HttpContext.RequestAborted);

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

        var order = await purchases.FindAsync(sessionId);
        if (order.Count == 0)
            return await IsAwaitingStripe(sessionId) ? Accepted() : NoPurchase();

        // No person means they asked to be deleted (PA-D21).
        if (!order[0].IsOpen || order[0].PersonId is null
            || clock.GetUtcNow() - order[0].CreatedAt >= ClaimWindow)
            return NoPurchase();

        var newKey = await purchases.GrantAsync([.. order.Select(p => p.Id)], Request.DeviceKey());
        logger.LogInformation("Order {OrderNumber} claimed.", order[0].OrderNumber);
        return Ok(new ClaimDto([.. order.Select(p => p.PlanId)], order[0].OrderNumber, newKey));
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

        return IsOurs(session) && StripeApi.Text(session, "status") != "expired"
            && clock.GetUtcNow() - DateTimeOffset.FromUnixTimeSeconds(session.GetProperty("created").GetInt64()) < ClaimWindow;
    }

    private async Task<IActionResult> Completed(JsonElement session)
    {
        // A session without our plan ids isn't from this site's checkout.
        // "no_payment_required" is a promotion code that took the price to nothing (PA-D25); "unpaid" is a slow
        // payment still clearing, which opens the plan at once (PA-D28).
        if (StripeApi.Text(session, "payment_status") is not ("paid" or "no_payment_required" or "unpaid")
            || !IsOurs(session))
            return Ok();

        if (configuration.SiteUrl() is not { } siteUrl)
        {
            logger.LogError("Set SITE_URL to record purchases.");
            return Unavailable(); // Stripe tries again.
        }

        // Before the person: a payment that clears days later must not bring back a deleted buyer (PA-D21).
        var sessionId = session.GetProperty("id").GetString()!;
        if ((await purchases.FindAsync(sessionId)).Count > 0)
            return Ok();

        var email = session.TryGetProperty("customer_details", out var customer) ? StripeApi.Text(customer, "email") : null;
        email ??= StripeApi.Text(session, "customer_email");
        if (await people.FindOrCreateAsync(email) is not { } person)
        {
            // The buyer checked out, so fail loudly: Stripe retries and shows the failure in its dashboard.
            logger.LogError("A completed checkout has no usable email.");
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Purchase not recorded");
        }

        if (!stripe.HasKey || await stripe.GetPlansAsync(sessionId, HttpContext.RequestAborted) is not { } plans)
            return Unavailable(); // Stripe tries again.

        if (await purchases.RecordAsync(person, sessionId, [.. plans.Select(p => (p.PlanId, p.AmountCents))], email!, session.GetProperty("currency").GetString()!, siteUrl)
            is { } recorded)
        {
            var order = recorded[0].Purchase.OrderNumber;
            emailSender.SendAfterResponse(Response, person, EmailTemplates.Purchase(order, recorded[0].Purchase.CreatedAt,
                [.. recorded.Select(r => LineOf(r.Purchase, plans) with { Url = r.Link })],
                StripeApi.Text(session, "payment_status") != "unpaid"));
            logger.LogInformation("Order {OrderNumber} recorded.", order);
        }

        return Ok();
    }

    /// <summary>A slow payment didn't clear: the order's plans lock again and the buyer gets one email (PA-D28).</summary>
    private async Task<IActionResult> Failed(JsonElement session)
    {
        if (!IsOurs(session))
            return Ok();

        // Failed before the completed event landed: answer with a failure, so Stripe sends this again.
        var sessionId = session.GetProperty("id").GetString()!;
        var order = await purchases.FindAsync(sessionId);
        if (configuration.SiteUrl() is not { } siteUrl || order.Count == 0)
            return Unavailable();

        // Read first: once the order is closed, a retry sends nothing. A deleted person gets no email (PA-D21).
        var person = order[0].PersonId is { } personId ? await people.FindAsync(personId) : null;
        if (!await links.FailOrderAsync(sessionId))
            return Ok();

        logger.LogInformation("Order {OrderNumber} closed: its payment failed.", order[0].OrderNumber);
        if (person is not null)
        {
            // Prices for the email only: without Stripe's answer, what was charged stands in.
            var prices = stripe.HasKey ? await stripe.GetPlansAsync(sessionId, HttpContext.RequestAborted) : null;
            var lines = new List<OrderLine>();
            foreach (var purchase in order)
                lines.Add(LineOf(purchase, prices) with { OpenOrder = await purchases.OpenOrderAsync(person.Id, purchase.PlanId) });
            emailSender.SendAfterResponse(Response, person, EmailTemplates.PaymentFailed(
                order[0].OrderNumber, order[0].CreatedAt, lines,
                new Uri(siteUrl, order.Count == 1 ? $"/{order[0].PlanId}" : "/plans")));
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
        if (!IsOurs(session))
            return Ok();

        // Refunded before the paid event landed: answer with a failure, so Stripe sends this again.
        var sessionId = session.GetProperty("id").GetString()!;
        var order = await purchases.FindAsync(sessionId);
        if (order.Count == 0)
            return Unavailable();

        await links.RefundOrderAsync(sessionId);
        logger.LogInformation("Order {OrderNumber} refunded.", order[0].OrderNumber);
        return Ok();
    }

    private string NameOf(Purchase purchase) => catalog.Get(purchase.PlanId)?.Identity.Name ?? purchase.PlanId;

    private OrderLine LineOf(Purchase purchase, IReadOnlyList<SessionLine>? prices) =>
        prices?.FirstOrDefault(p => p.PlanId == purchase.PlanId) is { } price
            ? new(purchase.PlanId, NameOf(purchase), price.ListCents, price.DiscountCents, price.AmountCents)
            : new(purchase.PlanId, NameOf(purchase), purchase.AmountCents, 0, purchase.AmountCents);

    /// <summary>Whether this site's checkout made the session.</summary>
    private static bool IsOurs(JsonElement session) =>
        session.ValueKind == JsonValueKind.Object && session.TryGetProperty("metadata", out var metadata)
            && StripeApi.Text(metadata, "planIds") is not null;

    private ObjectResult Unavailable() => Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
        title: "Payments unavailable", detail: "Payments aren't available right now.");

    private ObjectResult NoPurchase() => Problem(statusCode: StatusCodes.Status404NotFound,
        title: "No purchase", detail: "There is no purchase to claim.");

    [GeneratedRegex(@"^cs_[A-Za-z0-9_]{1,200}\z")]
    private static partial Regex SessionId();
}
