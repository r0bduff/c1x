using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Core.Engine;
using Plans.Core.Reference;

namespace Plans.Api.Controllers;

/// <summary>
/// The plan endpoints (ST-08). HTTP mapping only: the catalog and the engine do the work, and
/// nothing here names a specific plan.
/// </summary>
[ApiController]
[Route("api/v1/plans")]
public class PlansController(
    IPlanCatalog catalog, IReferenceDataProvider referenceData, PlanEngine engine, IOptions<StoresOptions> stores) : ControllerBase
{
    /// <summary>Every served plan (latest version), ordered by position: released ones only, unless UAT shows the rest (CR-20).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PlanSummaryDto>>(StatusCodes.Status200OK, "application/json")]
    public ActionResult<IReadOnlyList<PlanSummaryDto>> List() =>
        Ok(catalog.Listed().Select(PlanSummaryDto.From).ToList());

    /// <summary>The latest version of one plan: its identity, inputs and catalog options.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType<PlanDetailDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public ActionResult<PlanDetailDto> Get(string id) =>
        catalog.Get(id) is { } plan
            ? Ok(PlanDetailDto.From(plan, referenceData, engine))
            : PlanNotFound(id, version: null);

    /// <summary>
    /// Cleans the inputs, validates them and, when there are no errors, generates the model.
    /// Stores nothing. An input problem is still 200 (<c>outcome: invalid</c>, PE-D14); 404 is only
    /// for an unknown plan or version.
    /// </summary>
    [HttpPost("{id}/configure")]
    [EnableRateLimiting(ConfigureRateLimit.Policy)]
    [Consumes("application/json")]
    [ProducesResponseType<ConfigureResponseDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public ActionResult<ConfigureResponseDto> Configure(string id, ConfigureRequest request)
    {
        var result = engine.Configure(id, request.Version, request.ToRawInputs());
        return result.Outcome == ConfigureOutcome.NotFound
            ? PlanNotFound(id, request.Version)
            : Ok(ConfigureResponseDto.From(result, stores.Value));
    }

    private ObjectResult PlanNotFound(string id, int? version) => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Plan not found",
        detail: version is null ? $"There is no plan \"{id}\"." : $"There is no plan \"{id}\" version {version}.");
}
