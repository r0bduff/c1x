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
public sealed class UnlockController(Links links, TimeProvider clock, ILogger<UnlockController> logger) : ControllerBase
{
    [HttpPost("confirm")]
    [TakesDeviceKey]
    [ProducesResponseType<UnlockConfirmDto>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<UnlockConfirmDto>> Confirm(UnlockConfirmRequest request)
    {
        var started = clock.GetTimestamp();
        var (personId, deviceKey) = await links.ConfirmAsync(request.Token, request.Email, Request.DeviceKey());

        // Normalize the ordinary response time across a miss, a rejected link and a saved wrong try.
        var remaining = TimeSpan.FromMilliseconds(100) - clock.GetElapsedTime(started);
        if (remaining > TimeSpan.Zero)
            await Task.Delay(remaining, HttpContext.RequestAborted);

        if (personId is null)
            return Ok(new UnlockConfirmDto(Matched: false));

        logger.LogInformation("Device confirmed for person {PersonId}.", personId);
        return Ok(new UnlockConfirmDto(DeviceKey: deviceKey));
    }

    [HttpPost("check")]
    [TakesDeviceKey]
    [ProducesResponseType<UnlockCheckDto>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<UnlockCheckDto>> Check(UnlockCheckRequest request) =>
        Ok(new UnlockCheckDto(await links.IsJoinedAsync(request.Token, Request.DeviceKey())));
}
