using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Core.Engine;
using Plans.Core.Reference;
using Plans.Data.Accounts;

namespace Plans.Api.Controllers;

/// <summary>
/// The plan endpoints (ST-08). HTTP mapping only: the catalog and the engine do the work, and
/// nothing here names a specific plan.
/// </summary>
[ApiController]
[Route("api/v1/plans")]
public class PlansController(
    IPlanCatalog catalog, IReferenceDataProvider referenceData, PlanEngine engine, IOptions<StoresOptions> stores,
    Devices devices) : ControllerBase
{
    /// <summary>Every served plan (latest version), ordered by position: released ones only, unless UAT shows the rest (CR-20).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PlanSummaryDto>>(StatusCodes.Status200OK, "application/json")]
    public ActionResult<IReadOnlyList<PlanSummaryDto>> List() =>
        Ok(catalog.Listed().Select(PlanSummaryDto.From).ToList());

    /// <summary>One plan's identity, inputs and catalog options: the latest version, or the <c>version</c> asked for.</summary>
    [HttpGet("{id}")]
    [TakesDeviceKey]
    [ProducesResponseType<PlanDetailDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<PlanDetailDto>> Get(string id, [FromQuery] int? version = null)
    {
        if ((version is { } asked ? catalog.Get(id, asked) : catalog.Get(id)) is not { } plan)
            return PlanNotFound(id, version);

        var dto = PlanDetailDto.From(plan, referenceData, engine);
        return Ok(plan.Identity.Access == PlanAccess.Paid ? dto with { Owned = await devices.OwnsAsync(Request.DeviceKey(), id) } : dto);
    }

    /// <summary>
    /// Cleans the inputs, validates them and, when there are no errors, generates the model.
    /// Stores nothing. An input problem is still 200 (<c>outcome: invalid</c>, PE-D14); 404 is only
    /// for an unknown plan or version.
    /// </summary>
    [HttpPost("{id}/configure")]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.Policy)]
    [Consumes("application/json")]
    [ProducesResponseType<ConfigureResponseDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<ActionResult<ConfigureResponseDto>> Configure(string id, ConfigureRequest request)
    {
        // The paid check, after the released one: the database is only asked about a served paid plan.
        var plan = request.Version is { } version ? catalog.Get(id, version) : catalog.Get(id);
        var owned = plan?.Identity.Access == PlanAccess.Paid && await devices.OwnsAsync(Request.DeviceKey(), id);
        var result = engine.Configure(id, request.Version, request.ToRawInputs(), owned);
        return result.Outcome == ConfigureOutcome.NotFound
            ? PlanNotFound(id, request.Version)
            : Ok(ConfigureResponseDto.From(result, stores.Value));
    }

    private ObjectResult PlanNotFound(string id, int? version) => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Plan not found",
        detail: version is null ? $"There is no plan \"{id}\"." : $"There is no plan \"{id}\" version {version}.");
}
