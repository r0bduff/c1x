using System.Text.Json.Serialization;

namespace Plans.Api.Contracts;

// Classes keep request values out of MVC's trace log of action arguments. No price here: the catalog sets it (PA-D6).
public sealed class CheckoutRequest
{
    /// <summary>The plans in the cart.</summary>
    public string[]? PlanIds { get; init; }
}

public sealed class ClaimRequest
{
    public string? SessionId { get; init; }
}

public sealed record CheckoutDto(string Url);

public sealed record ClaimDto(
    string[] PlanIds,
    string OrderNumber,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? DeviceKey = null);
