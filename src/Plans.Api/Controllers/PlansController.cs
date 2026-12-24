using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Core.Engine;
using Plans.Core.Reference;
using Plans.Data.Accounts;
using Plans.Pdf;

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

    /// <summary>
    /// The build as a PDF (EP-Builds-and-Guide/ST-08), made on each request. A paid plan's only to a device that owns it
    /// (else 404); the free plan's only to a device that may see a saved build of it (else 403
    /// <c>PDF_NEEDS_EMAIL</c>). A build with a blocking error answers 400. Changes no saved build (PA-D30).
    /// </summary>
    [HttpPost("{id}/pdf")]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.Policy)]
    [Consumes("application/json")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "application/pdf")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<IActionResult> Pdf(string id, ConfigureRequest request)
    {
        var plan = request.Version is { } version ? catalog.Get(id, version) : catalog.Get(id);
        if (plan is null)
            return PlanNotFound(id, request.Version);

        var planId = plan.Identity.Id;
        var device = await devices.ResolveAsync(Request.DeviceKey());
        string? orderNumber = null;
        if (plan.Identity.Access == PlanAccess.Paid)
        {
            // Newest first, refunded and failed ones left out: the same rows OwnsAsync asks about.
            orderNumber = (await devices.PurchasesForAsync(device)).FirstOrDefault(p => p.PlanId == planId)?.OrderNumber;
            if (orderNumber is null)
                return PlanNotFound(id, request.Version);
        }
        else if ((await devices.BuildsForAsync(device, [planId])).Count == 0)
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden, title: "Save this build to get its PDF",
                detail: "The free plan's PDF needs an email. Save the build with one first.",
                extensions: new Dictionary<string, object?> { ["code"] = "PDF_NEEDS_EMAIL" });
        }

        // Owned only when a purchase was found: any other path to here gets the locked preview, which makes no PDF.
        var result = engine.Configure(planId, request.Version, request.ToRawInputs(), owned: orderNumber is not null);
        if (result.Outcome != ConfigureOutcome.Ok)
        {
            foreach (var error in result.Validation.Where(v => v.Severity == Core.Results.ValidationSeverity.Error))
                ModelState.AddModelError(error.Code, error.Message);
            return ValidationProblem(ModelState);
        }

        var pdf = PlanPdf.Build(result, plan.Schema, orderNumber, DateOnly.FromDateTime(DateTime.UtcNow));
        // Set here: File(bytes, type, name) writes the name without the quotes the contract has.
        Response.Headers.ContentDisposition = $"attachment; filename=\"cutonce-{planId}.pdf\"";
        return File(pdf, "application/pdf");
    }

    private ObjectResult PlanNotFound(string id, int? version) => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Plan not found",
        detail: version is null ? $"There is no plan \"{id}\"." : $"There is no plan \"{id}\" version {version}.");
}
