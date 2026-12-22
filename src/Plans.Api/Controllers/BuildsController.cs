using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Api.Email;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Results;
using Plans.Data.Accounts;

namespace Plans.Api.Controllers;

/// <summary>Saved builds: a build's size and progress against the builder's email (EP-Paid-Plans/ST-09).</summary>
[ApiController]
[Route("api/v1/builds")]
public sealed class BuildsController(
    Builds builds, Devices devices, People people, Links links, IPlanCatalog catalog, PlanEngine engine,
    EmailSender emailSender, IConfiguration configuration, PartitionedRateLimiter<string> emailLimit,
    ILogger<BuildsController> logger) : ControllerBase
{
    private const int MaxQueryLength = 2000;
    private const int MaxProgressBytes = 8 * 1024;

    /// <summary>
    /// Saves a build, or finds the one this email already saved at this size. A new build is emailed to its person.
    /// Never joins the device to the person (PA-D18).
    /// </summary>
    [HttpPost]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.SaveBuildPolicy)]
    [RequestSizeLimit(16 * 1024)]
    [ProducesResponseType<SaveBuildDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<ActionResult<SaveBuildDto>> Save(SaveBuildRequest request)
    {
        var plan = request.PlanId is not { } id ? null
            : request.Version is { } version ? catalog.Get(id, version) : catalog.Get(id);
        if (plan is null)
            return PlanNotFound();

        var identity = plan.Identity;
        var device = await devices.ResolveAsync(Request.DeviceKey());
        var paid = identity.Access == PlanAccess.Paid;
        if (paid && !(await devices.PurchasesForAsync(device)).Any(p => p.PlanId == identity.Id))
            return PlanNotFound();

        var noEmail = string.IsNullOrWhiteSpace(request.Email);
        if (noEmail ? !paid || device?.PersonId is null : People.NormalizeEmail(request.Email) is null)
            return Invalid("email", "Enter an email address.");

        if (request.Query?.Length > MaxQueryLength)
            return Invalid("query", "That address is too long.");

        var values = Values(request.Query, plan.Schema);
        var configured = engine.Configure(identity.Id, identity.Version, new RawInputs { Values = values }, owned: true);
        if (configured.Outcome != ConfigureOutcome.Ok)
        {
            foreach (var error in configured.Validation.Where(v => v.Severity == Core.Results.ValidationSeverity.Error))
                ModelState.AddModelError(error.Code, error.Message);
            return ValidationProblem(ModelState);
        }

        var query = string.Join('&', values.OrderBy(v => v.Key, StringComparer.Ordinal)
            .Select(v => $"{Uri.EscapeDataString(v.Key)}={Uri.EscapeDataString(v.Value)}"));
        var person = noEmail
            ? (await people.FindAsync(device!.PersonId!.Value))!
            : (await people.FindOrCreateAsync(request.Email))!;
        var build = await builds.FindAsync(person.Id, identity.Id, Builds.QueryHash(identity.Id, identity.Version, query));

        if (build is null)
        {
            // Shares the plans-back limiter (3 an hour per key). Two @s: no typed email can spend this budget.
            using var lease = emailLimit.AttemptAcquire("build@@" + person.Email);
            if (!lease.IsAcquired)
                return Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Too many requests",
                    detail: "Too many new builds for this email. Try again in an hour.");
        }

        string? newKey = null;
        if (device is null)
        {
            newKey = await devices.IssueAsync();
            device = (await devices.ResolveAsync(newKey))!;
        }

        if (build is null)
        {
            (build, var added) = await builds.AddAsync(person.Id, device.Id, identity.Id, identity.Version, query);
            if (added)
                await EmailAsync(person, build, identity.Name, configured.Result!);
        }

        return Ok(new SaveBuildDto(build.Id, newKey));
    }

    /// <summary>Replaces a build's progress; the last write wins.</summary>
    [HttpPut("{id}/progress")]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.ProgressPolicy)]
    [RequestSizeLimit(64 * 1024)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<IActionResult> Progress(string id, BuildProgressDto progress)
    {
        var device = await devices.ResolveAsync(Request.DeviceKey());
        var build = device is null ? null : await builds.ForDeviceAsync(device, id);
        if (build is null || catalog.Get(build.PlanId, build.Version) is not { } plan)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Build not found");

        // A NUL can't be stored as jsonb.
        if (progress.Have is null || progress.Done is null || progress.Have.Any(h => h is null || h.Contains('\0')))
            return Invalid("have", "Send have, done and last.");

        var json = JsonSerializer.Serialize(progress, JsonSerializerOptions.Web);
        if (Encoding.UTF8.GetByteCount(json) > MaxProgressBytes)
            return Invalid("progress", "Progress is limited to 8 KB.");

        var values = Values(build.Query, plan.Schema);
        var steps = engine.Configure(build.PlanId, build.Version, new RawInputs { Values = values }, owned: true)
            .Result?.Steps ?? [];
        // done holds step numbers; last is the step player's position, one past the end once finished.
        if (progress.Last < 0 || progress.Last > steps.Count || progress.Done.Except(steps.Select(s => s.Number)).Any())
            return Invalid("done", "Those steps aren't in this plan.");

        await builds.SetProgressAsync(build.Id, json);
        return NoContent();
    }

    /// <summary>The query's inputs for this plan, first value of each; anything else in the address is left out.</summary>
    private static Dictionary<string, string> Values(string? query, InputSchema schema) =>
        QueryHelpers.ParseQuery(query)
            .Where(pair => schema.Inputs.Any(input => input.Key == pair.Key) && !string.IsNullOrWhiteSpace(pair.Value[0]))
            .ToDictionary(pair => pair.Key, pair => pair.Value[0]!, StringComparer.Ordinal);

    private async Task EmailAsync(Person person, SavedBuild build, string planName, PlanResult result)
    {
        if (configuration.SiteUrl() is not { } siteUrl)
        {
            logger.LogError("Set SITE_URL to the site's HTTP or HTTPS address to send saved-build links.");
            return;
        }

        var size = string.Join(" · ", result.Summary.OfType<SingleSummaryValue>()
            .Where(s => s.Unit != SummaryUnit.Feet)   // board footage is shopping, not size
            .Select(s => $"{DisplayText.For(s.Value, s.Unit)} {s.Label.ToLowerInvariant()}"));
        var url = await links.IssueAsync(person, build, siteUrl);
        emailSender.SendAfterResponse(Response, person, EmailTemplates.SavedBuild(new(planName, size, url)));
        logger.LogInformation("Build saved for person {PersonId}.", person.Id);
    }

    private ActionResult Invalid(string key, string message)
    {
        ModelState.AddModelError(key, message);
        return ValidationProblem(ModelState);
    }

    private ObjectResult PlanNotFound() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Plan not found");
}
