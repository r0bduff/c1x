using System.Globalization;
using System.Net.Mail;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Api.Email;
using Plans.Api.Payments;
using Plans.Api.Support;
using Plans.Core.Engine;
using Plans.Data.Accounts;

namespace Plans.Api.Controllers;

/// <summary>
/// Photos and words about a finished build, taken only from someone with the plan in My plans and emailed to support
/// (EP-Site-Shell/ST-16), and the discount code that earns (ST-18). No photo or words a visitor sends are written to the
/// database, disk or logs; only which plan they sent, and its code.
/// </summary>
[ApiController]
[Route("api/v1/share-your-build")]
public sealed class ShareYourBuildController(
    Devices devices, People people, IPlanCatalog catalog, BuildInfo build, IConfiguration configuration,
    TurnstileVerifier turnstile, EmailSender sender, SharedBuilds shared, StripeApi stripe,
    ILogger<ShareYourBuildController> logger) : ControllerBase
{
    private const int MaxRequestBytes = 10 * 1024 * 1024;
    private const int MaxPhotoBytes = 3 * 1024 * 1024;

    /// <summary>A device's plans, each with its email mostly hidden. No key or an unknown one answers an empty list.</summary>
    [HttpGet]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.MePolicy)]
    [ProducesResponseType<ShareYourBuildDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<ActionResult<ShareYourBuildDto>> Get()
    {
        var plans = SellsPlans ? await OwnPlansAsync() : [];
        var sent = await shared.SentAsync(plans.Select(p => p.PersonId));
        return Ok(new ShareYourBuildDto([.. plans.Select(p => new SharePlanDto(
            p.PlanId, p.Name, p.OrderNumber is not null, Hide(p.Email), sent.Contains((p.PersonId, p.PlanId))))]));
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [TakesDeviceKey]
    [EnableRateLimiting(ConfigureRateLimit.ShareYourBuildPolicy)]
    [RefuseOversize]
    [RequestSizeLimit(MaxRequestBytes)]
    // ASP.NET spools a form file over 64 KB to a temp file; this keeps every photo in memory.
    [RequestFormLimits(MemoryBufferThreshold = MaxRequestBytes)]
    [ProducesResponseType<SupportSubmissionDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    public async Task<ActionResult<SupportSubmissionDto>> Post(
        [FromForm] ShareYourBuildRequest form, CancellationToken cancellationToken)
    {
        if (!SellsPlans)
            return NotFound();

        // Browsers send a textarea's line breaks as two characters; count them as the one the visitor typed.
        var story = form.Story?.ReplaceLineEndings("\n").Trim() ?? "";
        // One line each, so none can pass for another line of the email.
        var name = OneLine(form.DisplayName);
        var place = OneLine(form.Place);
        var handle = OneLine(form.Handle);
        var photos = form.Photos ?? [];
        var stars = int.TryParse(form.Rating, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0;

        var wrong =
            string.IsNullOrWhiteSpace(form.PlanId) ? "Choose which plan you built."
            : photos.Count is < 1 or > 3 ? "Add 1 to 3 photos."
            : photos.Any(p => p.Length > MaxPhotoBytes) ? "Each photo must be 3 MB or smaller."
            : stars is < 1 or > 5 ? "Choose a rating from 1 to 5 stars."
            : story.Length is < 1 or > 5000 ? "Tell us about your build in 1 to 5,000 characters."
            : name.Length is < 1 or > 60 ? "Enter a name to show, up to 60 characters."
            : place.Length > 100 ? "Keep where you built it to 100 characters."
            : handle.Length > 100 ? "Keep your handle to 100 characters."
            : !Ticked(form.Mine) ? "Tick that you took these photos and they're yours to share."
            : !Ticked(form.MayShow) ? "Tick that Cut Once can show your photos, name and review."
            : null;
        if (wrong is not null)
            return Refuse(wrong);

        var files = new List<EmailAttachment>();
        foreach (var photo in photos)
        {
            var bytes = new byte[photo.Length];
            await using (var stream = photo.OpenReadStream())
                await stream.ReadExactlyAsync(bytes, cancellationToken);
            // The first bytes, never the file's name or declared type.
            if (bytes is not [0xFF, 0xD8, 0xFF, ..])
                return Refuse("Each photo must be a JPEG.");
            files.Add(new($"build-{files.Count + 1}.jpg", "image/jpeg", bytes));
        }

        if (!await turnstile.VerifyAsync(form.TurnstileToken, ConfigureRateLimit.ClientAddress(HttpContext), cancellationToken))
            return Refuse("The spam check didn't pass. Try again.");

        if ((await OwnPlansAsync()).FirstOrDefault(p => p.PlanId == form.PlanId) is not { } plan)
            return Problem(statusCode: StatusCodes.Status403Forbidden,
                detail: "We can't find that plan on this device. Get your plans back first, then try again.");

        if (!stripe.HasKey || configuration.SiteUrl() is not { } siteUrl)
        {
            logger.LogError("Set STRIPE_SECRET_KEY and SITE_URL to take in builds: each one earns a discount code.");
            return NotSent();
        }

        var lines = new List<string>
        {
            $"Plan: {plan.Name}",
            plan.OrderNumber is null ? "Free build" : $"Bought: order {plan.OrderNumber}",
            $"Rating: {stars} of 5",
            $"Name to show: {name}",
            $"Place: {(place.Length == 0 ? "None" : place)}",
            $"Handle: {(handle.Length == 0 ? "None" : handle)}",
            $"Email: {plan.Email}",
        };
        if (OnThisSite(form.BuildLink) is { } link)
            lines.Add($"Build link: {link}");
        // The consents, in the page's words (ST-17 Req 4).
        lines.Add("Ticked: I took these photos and they're mine to share.");
        lines.Add("Ticked: Cut Once can show my photos, name and review on this site and its social accounts. "
            + "I can ask for them to come down at any time.");
        lines.Add($"Site version: {build.Version}");

        // SmtpClient can't send some addresses My plans accepts as Reply-To, and the visitor can't change theirs here.
        // Send without it: the email's text has the address.
        var replyTo = Ascii.IsValid(plan.Email) && MailAddress.TryCreate(plan.Email, out _) ? plan.Email : null;
        string? code = null;
        var outcome = await shared.SendOnceAsync(plan.PersonId, plan.PlanId,
            key => stripe.CreateBuildCodeAsync(key, cancellationToken),
            made =>
            {
                code = made;
                // The story last: it may hold any number of lines.
                var text = string.Join('\n', [.. lines, $"Code sent: {made}", "", "Story:", story]);
                return sender.TrySendAsync(configuration["Support:To"]!,
                    new EmailContent($"Build photos: {plan.Name}", text, null, files), replyTo, TimeSpan.FromSeconds(30));
            });
        if (outcome == ShareOutcome.AlreadySent)
            return Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "You've already shown us this one. Your code is in your email.");
        if (outcome == ShareOutcome.Failed)
            return NotSent();

        // To the address the plan is held under, not the person's normalized one.
        sender.SendAfterResponse(Response, new Person { Id = plan.PersonId, Email = plan.Email },
            EmailTemplates.BuildCode(code!, new Uri(siteUrl, "/plans")));
        return Accepted(new SupportSubmissionDto($"Your discount code is on its way to {Hide(plan.Email)}."));
    }

    private bool SellsPlans => catalog.Listed().Any(p => p.Access == PlanAccess.Paid);

    /// <summary>Each plan in My plans once: bought ones first, then saved builds, each with the email that holds it.</summary>
    private async Task<IReadOnlyList<OwnPlan>> OwnPlansAsync()
    {
        var (purchases, builds) = await devices.MyPlansAsync(catalog, Request.DeviceKey());
        var plans = new List<OwnPlan>();
        foreach (var purchase in purchases)
            Add(purchase.PlanId, purchase.OrderNumber, purchase.PersonId, purchase.Email);
        foreach (var saved in builds)
            if (plans.All(p => p.PlanId != saved.PlanId))
                Add(saved.PlanId, null, saved.PersonId, (await people.FindAsync(saved.PersonId))?.Email);
        return plans;

        // A plan hidden on this site has no generator here, so it doesn't count.
        void Add(string planId, string? orderNumber, long? personId, string? email)
        {
            if (personId is { } person && email is not null
                && catalog.Get(planId) is { } plan && plans.All(p => p.PlanId != planId))
                plans.Add(new(planId, plan.Identity.Name, orderNumber, person, email));
        }
    }

    /// <summary><c>r•••@gmail.com</c>; a one-letter name shows none of it, or that would be the whole address.</summary>
    private static string Hide(string email)
    {
        var at = email.LastIndexOf('@');
        return (at > 1 ? email[..1] : "") + "•••" + email[at..];
    }

    /// <summary>The link when it is an address on <c>SITE_URL</c> of at most 500 characters, otherwise null.</summary>
    private string? OnThisSite(string? link) =>
        link is { Length: <= 500 } && configuration.SiteUrl() is { } site
            && Uri.TryCreate(link, UriKind.Absolute, out var url) && url.UserInfo.Length == 0
            && Uri.Compare(url, site, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0
                ? url.AbsoluteUri
                : null;

    private static string OneLine(string? text) => text?.ReplaceLineEndings(" ").Trim() ?? "";

    private static bool Ticked(string? value) => bool.TryParse(value, out var ticked) && ticked;

    private ObjectResult NotSent() =>
        Problem(statusCode: StatusCodes.Status503ServiceUnavailable, detail: SupportController.NotSent);

    private ObjectResult Refuse(string sentence) =>
        Problem(statusCode: StatusCodes.Status400BadRequest, detail: sentence);

    private sealed record OwnPlan(string PlanId, string Name, string? OrderNumber, long PersonId, string Email);

    /// <summary>413 from the declared length, before the form is read: reading an oversized one would answer 400.</summary>
    private sealed class RefuseOversizeAttribute : Attribute, IResourceFilter
    {
        public void OnResourceExecuting(ResourceExecutingContext context)
        {
            if (context.HttpContext.Request.ContentLength > MaxRequestBytes)
                context.Result = new ObjectResult(new ProblemDetails
                {
                    Status = StatusCodes.Status413PayloadTooLarge,
                    Title = "Request too large",
                    Detail = "Those photos are too large together. Send at most 10 MB.",
                })
                { StatusCode = StatusCodes.Status413PayloadTooLarge, ContentTypes = { "application/problem+json" } };
        }

        public void OnResourceExecuted(ResourceExecutedContext context)
        {
        }
    }
}
