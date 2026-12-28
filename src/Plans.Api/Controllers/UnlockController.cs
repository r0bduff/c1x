using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Data.Accounts;

namespace Plans.Api.Controllers;

[ApiController]
[Route("api/v1/unlock")]
[EnableRateLimiting(ConfigureRateLimit.UnlockPolicy)]
[ProducesResponseType<UnlockLockoutDto>(StatusCodes.Status429TooManyRequests, "application/json")]
public sealed class UnlockController(Links links, ILogger<UnlockController> logger) : ControllerBase
{
    [HttpPost("confirm")]
    [TakesDeviceKey]
    [ProducesResponseType<UnlockConfirmDto>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<UnlockConfirmDto>> Confirm(UnlockConfirmRequest request)
    {
        var opened = await links.OpenAsync(request.Token, Request.DeviceKey());
        if (opened is null)
            return Ok(new UnlockConfirmDto(Matched: false));

        logger.LogInformation("Device confirmed for person {PersonId}.", opened.PersonId);
        return Ok(new UnlockConfirmDto(null, opened.DeviceKey, opened.PlanId, opened.Query, opened.Version));
    }
}
