using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Api.Email;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Data.Accounts;

namespace Plans.Api.Controllers;

[ApiController]
[Route("api/v1/plans-back")]
public sealed class PlansBackController(
    Links links, IPlanCatalog catalog, PlanEngine engine, EmailSender emailSender, IConfiguration configuration,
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

        if (configuration.SiteUrl() is not { } siteUrl)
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
                // A build's row shows its size (ST-04 Req 5); its id only if it no longer configures.
                var build = plan is null || item.Query is null ? null
                    : engine.Configure(item.PlanId, item.Version,
                        new RawInputs { Values = BuildSize.Values(item.Query, plan.Schema) }, owned: true).Result;
                return new PlanEmailLink(plan?.Identity.Name ?? item.PlanId,
                    build is null ? item.Detail : BuildSize.Text(build), item.Url);
            }).ToArray();
            emailSender.SendAfterResponse(Response, person, EmailTemplates.PlansBack(rows));
            logger.LogInformation("Recovery links issued for person {PersonId}.", person.Id);
        }

        return Accepted();
    }
}
