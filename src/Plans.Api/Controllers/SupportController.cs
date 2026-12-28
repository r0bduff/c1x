using System.Net.Mail;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Api.Email;
using Plans.Api.Support;
using Plans.Core.Engine;

namespace Plans.Api.Controllers;

[ApiController]
[Route("api/v1/support")]
public class SupportController(
    IPlanCatalog plans, BuildInfo build, IConfiguration configuration, TurnstileVerifier turnstile,
    EmailSender sender) : ControllerBase
{
    /// <summary>CR-14's words for an email that didn't go.</summary>
    internal const string NotSent = "That didn't send. Your message is still here. Try again in a minute.";

    [HttpGet("config")]
    [ProducesResponseType<SupportConfigDto>(StatusCodes.Status200OK, "application/json")]
    public ActionResult<SupportConfigDto> GetConfig() =>
        Ok(new SupportConfigDto(configuration[TurnstileVerifier.SiteKeySetting] ?? ""));

    [HttpPost]
    [EnableRateLimiting(ConfigureRateLimit.SupportPolicy)]
    [ProducesResponseType<SupportSubmissionDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    public async Task<ActionResult<SupportSubmissionDto>> Submit(SupportRequest request, CancellationToken cancellationToken)
    {
        if (request.Topic is not ("question" or "refund"))
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "Choose a question or a refund request.");

        // SmtpClient fails on many non-ASCII Reply-To addresses, so the message could never be sent.
        if (!MailAddress.TryCreate(request.Email, out var visitor) || visitor.Address != request.Email || !Ascii.IsValid(request.Email))
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "Enter a valid email address.");

        var refund = request.Topic == "refund";
        var plan = refund && request.PlanId is not null ? plans.Get(request.PlanId)?.Identity : null;
        if (refund && plan?.Access != PlanAccess.Paid)
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "Choose a paid plan for your refund request.");
        if (!refund && request.PlanId is not null)
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "Choose a plan only for a refund request.");

        if (!await turnstile.VerifyAsync(request.TurnstileToken, ConfigureRateLimit.ClientAddress(HttpContext), cancellationToken))
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "The spam check didn't pass. Try again.");

        var subject = plan is null ? "Question from the site" : $"Refund request: {plan.Name}";
        var text = $"""
            Topic: {request.Topic}
            Email: {visitor.Address}
            Plan: {plan?.Name ?? "None"}
            Site version: {build.Version}

            {request.Message}
            """;
        if (!await sender.TrySendAsync(configuration["Support:To"]!, new EmailContent(subject, text, null), visitor.Address))
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                detail: NotSent);
        return Accepted(new SupportSubmissionDto("Sent. The reply comes from support@cutonce.build, usually within a couple of days."));
    }
}
