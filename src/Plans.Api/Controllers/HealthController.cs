using Microsoft.AspNetCore.Mvc;
using Plans.Api.Configuration;
using Plans.Api.Contracts;

namespace Plans.Api.Controllers;

/// <summary>
/// Liveness plus build info (EP-Release-Pipeline/ST-01). Unauthenticated, cheap and free of
/// database calls: the VM's checks, the site's UAT banner and the QA agent all call it.
/// </summary>
[ApiController]
[Route("api/v1/health")]
public class HealthController(BuildInfo build, IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Health and build info")]
    [EndpointDescription("Returns 200 while the app is up, with the running build's version, commit, build time and environment. Never touches the database.")]
    [ProducesResponseType<HealthDto>(StatusCodes.Status200OK, "application/json")]
    public ActionResult<HealthDto> GetHealth() =>
        Ok(new HealthDto("ok", build.Version, build.Commit, build.BuiltAt, environment.EnvironmentName));
}
