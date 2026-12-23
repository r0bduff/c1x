using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Core.Engine;
using Plans.Data.Accounts;

namespace Plans.Api.Controllers;

/// <summary>What this device holds (EP-Paid-Plans/ST-01 Req 6).</summary>
[ApiController]
[Route("api/v1/me")]
public class MeController(Devices devices, IPlanCatalog catalog) : ControllerBase
{
    /// <summary>
    /// The plans bought by this device's person or paid for on this device, refunded ones left out, newest first. No
    /// key or an unknown one answers an empty list, never 401. Never returns an email.
    /// </summary>
    [HttpGet]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.MePolicy)]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<ActionResult<MeDto>> Get()
    {
        var device = await devices.ResolveAsync(Request.DeviceKey());
        var purchases = await devices.PurchasesForAsync(device);
        var accessiblePlans = purchases.Select(p => p.PlanId)
            .Union(catalog.Listed().Where(p => p.Access == PlanAccess.Free).Select(p => p.Id)).ToArray();
        var builds = await devices.BuildsForAsync(device, accessiblePlans);
        return Ok(new MeDto(
            [.. purchases.Select(p => new MePlanDto(p.PlanId, p.OrderNumber))],
            [.. builds.Select(b => new MeBuildDto(b.Id, b.PlanId, b.Version, b.Query,
                JsonSerializer.Deserialize<BuildProgressDto>(b.Progress, JsonSerializerOptions.Web)!, b.UpdatedAt))]));
    }
}
