using System.ComponentModel.DataAnnotations;

namespace Plans.Api.Contracts;

// A class keeps the visitor's email and message out of MVC's trace log of action arguments.
public sealed class SupportRequest
{
    [Required]
    public required string Topic { get; init; }

    [Required, EmailAddress]
    public required string Email { get; init; }

    public string? PlanId { get; init; }

    [Required, StringLength(5000, MinimumLength = 1)]
    public required string Message { get; init; }

    public string? TurnstileToken { get; init; }
}

public sealed record SupportConfigDto(string TurnstileSiteKey);

public sealed record SupportSubmissionDto(string Message);
