using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Api.Email;
using Plans.Core.Engine;
using Plans.Data.Accounts;

namespace Plans.Api.Controllers;

[ApiController]
[Route("api/v1/plans-back")]
public sealed class PlansBackController(
    Links links, IPlanCatalog catalog, EmailSender emailSender, IConfiguration configuration,
    PartitionedRateLimiter<string> emailLimit, ILogger<PlansBackController> logger) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting(ConfigureRateLimit.PlansBackPolicy)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Post(PlansBackRequest request)
    {
        if (People.NormalizeEmail(request.Email) is not { } email)
            return Accepted();

        using var lease = emailLimit.AttemptAcquire(email);
        if (!lease.IsAcquired)
            return Accepted();

        if (!Uri.TryCreate(configuration["SITE_URL"], UriKind.Absolute, out var siteUrl)
            || siteUrl.Scheme is not ("http" or "https") || siteUrl.UserInfo.Length != 0)
        {
            logger.LogError("Set SITE_URL to the site's HTTP or HTTPS address to send recovery links.");
            return Accepted();
        }

        var (person, issued) = await links.RecoverAsync(email, siteUrl);
        if (person is not null && issued.Count > 0)
        {
            var rows = issued.Select(item =>
            {
                var plan = item.Version is { } version ? catalog.Get(item.PlanId, version) : catalog.Get(item.PlanId);
                return new PlanEmailLink(plan?.Identity.Name ?? item.PlanId, item.Detail, item.Url);
            }).ToArray();
            emailSender.SendAfterResponse(Response, person, EmailTemplates.PlansBack(rows));
            logger.LogInformation("Recovery links issued for person {PersonId}.", person.Id);
        }

        return Accepted();
    }
}
