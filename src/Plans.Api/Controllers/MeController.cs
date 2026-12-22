using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Data.Accounts;

namespace Plans.Api.Controllers;

/// <summary>What this device holds (EP-Paid-Plans/ST-01 Req 6).</summary>
[ApiController]
[Route("api/v1/me")]
public class MeController(Devices devices) : ControllerBase
{
    /// <summary>
    /// The plans bought by this device's person, refunded ones left out, newest first. No key, an unknown one or a
    /// device with no person answers an empty list, never 401. Never returns an email.
    /// </summary>
    [HttpGet]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.MePolicy)]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<ActionResult<MeDto>> Get() =>
        Ok(new MeDto([.. (await devices.PurchasesAsync(Request.DeviceKey())).Select(p => new MePlanDto(p.PlanId, p.OrderNumber))]));
}
