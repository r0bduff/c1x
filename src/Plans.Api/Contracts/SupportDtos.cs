using System.ComponentModel.DataAnnotations;

namespace Plans.Api.Contracts;

public sealed record SupportRequest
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
