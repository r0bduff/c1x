using System.Text.Json.Serialization;

namespace Plans.Api.Contracts;

// Classes keep request values out of MVC's trace log of action arguments.
public sealed class UnlockConfirmRequest
{
    public string? Token { get; init; }
}

public sealed class PlansBackRequest
{
    public string? Email { get; init; }
}

/// <summary>Where the opened link leads, or <c>matched: false</c> when it opens nothing.</summary>
public sealed record UnlockConfirmDto(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? Matched = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? DeviceKey = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? PlanId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Query = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Version = null);

public sealed record UnlockLockoutDto(string Message)
{
    public static readonly UnlockLockoutDto Reply = new(
        "Too many links were opened from this network. Try again in an hour.");
}
