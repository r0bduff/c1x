using System.Text.Json.Serialization;

namespace Plans.Api.Contracts;

// Classes keep request values out of MVC's trace log of action arguments.
public sealed class UnlockConfirmRequest
{
    public string? Token { get; init; }
    public string? Email { get; init; }
}

public sealed class UnlockCheckRequest
{
    public string? Token { get; init; }
}

public sealed class PlansBackRequest
{
    public string? Email { get; init; }
}

public sealed record UnlockConfirmDto(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? Matched = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? DeviceKey = null);

public sealed record UnlockCheckDto(bool Joined);

public sealed record UnlockLockoutDto(string Message)
{
    public static readonly UnlockLockoutDto Reply = new(
        "Too many tries on this device. Try again in an hour, or ask for a fresh link on Get my plans back.");
}
