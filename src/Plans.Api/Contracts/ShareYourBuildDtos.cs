using Microsoft.AspNetCore.Mvc;

namespace Plans.Api.Contracts;

/// <summary>The plans this device can show us (EP-Site-Shell/ST-16 Req 3).</summary>
public sealed record ShareYourBuildDto(IReadOnlyList<SharePlanDto> Plans);

/// <summary>
/// <paramref name="Email"/> is mostly hidden; the whole address is never returned. <paramref name="Sent"/>: this plan
/// has already been shown to us and earned its code (ST-18).
/// </summary>
public sealed record SharePlanDto(string PlanId, string Name, bool Bought, string Email, bool Sent);

/// <summary>
/// The multipart form (ST-16 Req 4). Everything is optional text here so the action can answer each wrong field in one
/// plain sentence. A class, not a record, keeps the visitor's words out of MVC's trace log of action arguments.
/// </summary>
public sealed class ShareYourBuildRequest
{
    [FromForm(Name = "photos")] public List<IFormFile>? Photos { get; init; }
    [FromForm(Name = "planId")] public string? PlanId { get; init; }
    [FromForm(Name = "rating")] public string? Rating { get; init; }
    [FromForm(Name = "story")] public string? Story { get; init; }
    [FromForm(Name = "displayName")] public string? DisplayName { get; init; }
    [FromForm(Name = "buildLink")] public string? BuildLink { get; init; }
    [FromForm(Name = "place")] public string? Place { get; init; }
    [FromForm(Name = "handle")] public string? Handle { get; init; }
    [FromForm(Name = "mine")] public string? Mine { get; init; }
    [FromForm(Name = "mayShow")] public string? MayShow { get; init; }
    [FromForm(Name = "turnstileToken")] public string? TurnstileToken { get; init; }
}
