using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Api.Email;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Results;
using Plans.Data.Accounts;
using Plans.Pdf;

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
    /// Saves a build, or finds the one this email already has of this plan (PA-D30), which keeps its own size and
    /// progress whatever size was sent. A new build is emailed to its person, and so is one this device may not see
    /// (CR-12). Never joins the device to the person (PA-D18).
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
        var purchase = paid ? (await devices.PurchasesForAsync(device)).FirstOrDefault(p => p.PlanId == identity.Id) : null;
        if (paid && purchase is null)
            return PlanNotFound();

        // The plan's buyer owns a paid build (CR-12 Req 4); a buyer who asked to be deleted leaves the device's person.
        var ownerId = purchase?.PersonId ?? device?.PersonId;
        var noEmail = string.IsNullOrWhiteSpace(request.Email);
        if (noEmail ? !paid || ownerId is null : People.NormalizeEmail(request.Email) is null)
            return Invalid("email", "Enter an email address.");

        if (Size(request.Query, plan, out var query) is { } refused)
            return refused;

        var person = noEmail
            ? (await people.FindAsync(ownerId!.Value))!
            : (await people.FindOrCreateAsync(request.Email))!;
        var build = await builds.FindAsync(person.Id, identity.Id);

        var send = build is null || (!noEmail && !await SeesAsync(device, build));
        if (send)
        {
            // Shares the plans-back limiter (3 an hour per key). Two @s: no typed email can spend this budget.
            using var lease = emailLimit.AttemptAcquire("build@@" + person.Email);
            if (!lease.IsAcquired)
                return Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Too many requests",
                    detail: "Too many build emails for this address. Try again in an hour.");
        }

        var isNew = build is null;
        (device, build, var newKey, var added) = await KeepAsync(device, build, person, identity, query);
        // Another request saved it first: its link still goes to a device that can't see it.
        if (isNew)
            send = added || (!noEmail && !await SeesAsync(device, build));

        if (send)
            await EmailAsync(person, build, identity.Name);

        // The buyer's build from another device: this one only paid, so it may not open it (PA-D25).
        if (noEmail && !await SeesAsync(device, build))
            return Invalid("build", "This build is saved on another device. Open the link in its email to pick it up here.");

        return Ok(new SaveBuildDto(build.Id, build.Revision, newKey));
    }

    /// <summary>
    /// Emails the PDF of this size with a link to the build (EP-Builds-and-Guide/ST-12). A free plan: saves this size
    /// as the build of the typed email, unless it has one already, which stays as it was (PA-D30), and the PDF email
    /// takes the saved-build email's place. A paid plan: only for a device that owns it, and only to the email on its
    /// purchase. The reply is the same for any email.
    /// </summary>
    [HttpPost("/api/v1/plans/{id}/pdf/email")]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.SaveBuildPolicy)]
    [RequestSizeLimit(16 * 1024)]
    [ProducesResponseType<PdfEmailDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<ActionResult<PdfEmailDto>> EmailPdf(string id, PdfEmailRequest request)
    {
        var plan = request.Version is { } version ? catalog.Get(id, version) : catalog.Get(id);
        if (plan is null)
            return PlanNotFound();

        var identity = plan.Identity;
        var device = await devices.ResolveAsync(Request.DeviceKey());
        var paid = identity.Access == PlanAccess.Paid;
        var purchase = paid ? (await devices.PurchasesForAsync(device)).FirstOrDefault(p => p.PlanId == identity.Id) : null;
        if (paid && (purchase?.PersonId is null || purchase.Email is null))
            return PlanNotFound();
        if (!paid && People.NormalizeEmail(request.Email) is null)
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Enter an email address.",
                extensions: new Dictionary<string, object?> { ["code"] = "EMAIL_INVALID" });

        var result = engine.Configure(identity.Id, identity.Version, request.ToRawInputs(), owned: paid);
        if (result.Outcome != ConfigureOutcome.Ok)
            return Refused(result);

        var person = paid
            ? (await people.FindAsync(purchase!.PersonId!.Value))!
            : (await people.FindOrCreateAsync(request.Email))!;

        // Shares the plans-back limiter (3 an hour per key), on its own count.
        using var lease = emailLimit.AttemptAcquire("pdf@@" + person.Email);
        if (!lease.IsAcquired)
            return Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Too many requests",
                detail: ConfigureRateLimit.TryInAnHour);

        // The PDF cover's address; its query is this size's saved-build query.
        var address = new Uri(PlanPdf.PageAddress(identity.Id, result.Inputs, plan.Schema));
        var build = await builds.FindAsync(person.Id, identity.Id);
        string? newKey = null;
        if (!paid)
        {
            var query = Canonical(BuildSize.Values(address.Query, plan.Schema));
            (_, build, newKey, _) = await KeepAsync(device, build, person, identity, query);
        }

        if (configuration.SiteUrl() is not { } siteUrl)
        {
            logger.LogError("Set SITE_URL to the site's HTTP or HTTPS address to send PDF emails.");
        }
        else
        {
            var pdf = PlanPdf.Build(result, plan.Schema, purchase?.OrderNumber, DateOnly.FromDateTime(DateTime.UtcNow));
            var link = purchase is null
                ? await links.IssueAsync(person, build!, siteUrl)
                : await links.IssueAsync(person, purchase, siteUrl);

            // The build the link picks up can be another size than the PDF (PA-D30).
            var saved = build is null ? null : Configured(build);
            var other = build is not null && (saved is null
                || PlanPdf.PageAddress(identity.Id, saved.Inputs, catalog.Get(build.PlanId, build.Version)!.Schema)
                    != address.OriginalString);
            var size = !other ? BuildSize.Text(result.Result!)
                : $"Your saved build: {(saved is null ? build!.Id : BuildSize.Text(saved.Result!))}";

            var recipient = purchase is null ? person : new Person { Id = person.Id, Email = purchase.Email! };
            emailSender.SendAfterResponse(Response, recipient, EmailTemplates.Pdf(
                new(identity.Name, size, link), purchase?.OrderNumber, other ? address : null,
                new($"cutonce-{identity.Id}.pdf", "application/pdf", pdf)));
            logger.LogInformation("PDF emailed to person {PersonId}.", person.Id);
        }

        return Accepted(paid ? new PdfEmailDto() : new PdfEmailDto(build!.Id, newKey));
    }

    /// <summary>
    /// Moves a build to another size, on the plan's newest version, and starts its progress over (DF-010). It keeps its
    /// id and sends no email. 409, and nothing changed, when it has something done and <c>startOver</c> isn't true.
    /// </summary>
    [HttpPut("{id}")]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.ProgressPolicy)]
    [RequestSizeLimit(16 * 1024)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<IActionResult> Change(string id, ChangeBuildRequest request)
    {
        var device = await devices.ResolveAsync(Request.DeviceKey());
        var build = device is null ? null : await builds.ForDeviceAsync(device, id);
        if (build is null || catalog.Get(build.PlanId) is not { } plan)
            return BuildNotFound();
        // A refunded plan's build is out of reach, as in /me.
        if (plan.Identity.Access == PlanAccess.Paid
            && (await devices.PurchasesForAsync(device)).All(p => p.PlanId != build.PlanId))
            return BuildNotFound();
        if (Size(request.Query, plan, out var query) is { } refused)
            return refused;

        return await builds.ChangeSizeAsync(build.Id, plan.Identity.Version, query, request.StartOver)
            ? NoContent()
            : Problem(statusCode: StatusCodes.Status409Conflict, title: "This build has steps or shopping items done",
                detail: "Changing its size starts them over. Send startOver to do that.");
    }

    /// <summary>
    /// Replaces a build's progress; the last write wins. 409, and nothing saved, when the build has moved to another size
    /// or version than the one sent, or has changed size since the <c>revision</c> sent (DF-010).
    /// </summary>
    [HttpPut("{id}/progress")]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.ProgressPolicy)]
    [RequestSizeLimit(64 * 1024)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<IActionResult> Progress(string id, SaveProgressRequest progress)
    {
        var device = await devices.ResolveAsync(Request.DeviceKey());
        var build = device is null ? null : await builds.ForDeviceAsync(device, id);
        if (build is null || catalog.Get(build.PlanId, build.Version) is not { } plan)
            return BuildNotFound();

        // A NUL can't be stored as jsonb.
        if (progress.Have is null || progress.Done is null || progress.Have.Any(h => h is null || h.Contains('\0')))
            return Invalid("have", "Send have, done and last.");

        if (progress.Version is not { } version || progress.Query is null)
            return Invalid("query", "Send the build's version and query.");

        var hash = Builds.QueryHash(build.PlanId, version, Canonical(BuildSize.Values(progress.Query, plan.Schema)));
        if (progress.Revision != build.Revision || !hash.AsSpan().SequenceEqual(build.QueryHash))
            return SizeChanged();

        var json = JsonSerializer.Serialize(
            new BuildProgressDto(progress.Have, progress.Done, progress.Last), JsonSerializerOptions.Web);
        if (Encoding.UTF8.GetByteCount(json) > MaxProgressBytes)
            return Invalid("progress", "Progress is limited to 8 KB.");

        var values = BuildSize.Values(build.Query, plan.Schema);
        var steps = engine.Configure(build.PlanId, build.Version, new RawInputs { Values = values }, owned: true)
            .Result?.Steps ?? [];
        // done holds step numbers; last is the step player's position, one past the end once finished.
        if (progress.Last < 0 || progress.Last > steps.Count || progress.Done.Except(steps.Select(s => s.Number)).Any())
            return Invalid("done", "Those steps aren't in this plan.");

        return await builds.SetProgressAsync(build.Id, hash, progress.Revision, json) ? NoContent() : SizeChanged();
    }

    /// <summary>The address's canonical query, or the 400 that says why it can't be built.</summary>
    private ActionResult? Size(string? address, IPlanGenerator plan, out string query)
    {
        query = "";
        if (address?.Length > MaxQueryLength)
            return Invalid("query", "That address is too long.");

        var values = BuildSize.Values(address, plan.Schema);
        var configured = engine.Configure(plan.Identity.Id, plan.Identity.Version, new RawInputs { Values = values }, owned: true);
        if (configured.Outcome != ConfigureOutcome.Ok)
            return Refused(configured);

        query = Canonical(values);
        return null;
    }

    private ActionResult Refused(ConfigureResult configured)
    {
        foreach (var error in configured.Validation.Where(v => v.Severity == Core.Results.ValidationSeverity.Error))
            ModelState.AddModelError(error.Code, error.Message);
        return ValidationProblem(ModelState);
    }

    /// <summary>The build at its own size; null if it no longer configures.</summary>
    private ConfigureResult? Configured(SavedBuild build)
    {
        if (catalog.Get(build.PlanId, build.Version) is not { } plan)
            return null;

        var configured = engine.Configure(build.PlanId, build.Version,
            new RawInputs { Values = BuildSize.Values(build.Query, plan.Schema) }, owned: true);
        return configured.Result is null ? null : configured;
    }

    /// <summary>The save: a device when there is none, and the build when the person has none of this plan.</summary>
    private async Task<(Device Device, SavedBuild Build, string? NewKey, bool Added)> KeepAsync(
        Device? device, SavedBuild? build, Person person, PlanIdentity identity, string query)
    {
        string? newKey = null;
        if (device is null)
        {
            newKey = await devices.IssueAsync();
            device = (await devices.ResolveAsync(newKey))!;
        }

        var added = false;
        if (build is null)
            (build, added) = await builds.AddAsync(person.Id, device.Id, identity.Id, identity.Version, query);
        return (device, build, newKey, added);
    }

    private static string Canonical(Dictionary<string, string> values) =>
        string.Join('&', values.OrderBy(v => v.Key, StringComparer.Ordinal)
            .Select(v => $"{Uri.EscapeDataString(v.Key)}={Uri.EscapeDataString(v.Value)}"));

    private async Task<bool> SeesAsync(Device? device, SavedBuild build) =>
        device is not null && await builds.ForDeviceAsync(device, build.Id) is not null;

    private async Task EmailAsync(Person person, SavedBuild build, string planName)
    {
        if (configuration.SiteUrl() is not { } siteUrl)
        {
            logger.LogError("Set SITE_URL to the site's HTTP or HTTPS address to send saved-build links.");
            return;
        }

        var url = await links.IssueAsync(person, build, siteUrl);
        // The build's own size, which can differ from the one just typed (DF-010 Req 7); its id if it no longer configures.
        var size = Configured(build)?.Result;
        emailSender.SendAfterResponse(Response, person, EmailTemplates.SavedBuild(
            new(planName, size is null ? $"Saved build {build.Id}" : BuildSize.Text(size), url)));
        logger.LogInformation("Build link emailed to person {PersonId}.", person.Id);
    }

    private ActionResult Invalid(string key, string message)
    {
        ModelState.AddModelError(key, message);
        return ValidationProblem(ModelState);
    }

    private ObjectResult BuildNotFound() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Build not found");

    private ObjectResult SizeChanged() =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: "This build has changed size",
            detail: "Nothing was saved. Open the build again to carry on at its size now.");

    private ObjectResult PlanNotFound() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Plan not found");
}
