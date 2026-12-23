using System.Text.Json.Serialization;

namespace Plans.Api.Contracts;

// A class keeps request values (the email) out of MVC's trace log of action arguments.
public sealed class SaveBuildRequest
{
    /// <summary>Left out only by the build page of an owned paid plan: the device's person, or else the plan's buyer, is used.</summary>
    public string? Email { get; init; }
    public string? PlanId { get; init; }

    /// <summary>The plan version; null (or left out) means the latest.</summary>
    public int? Version { get; init; }

    /// <summary>The plan page's address query, e.g. <c>bays=5&amp;rows=4</c>; empty for the default build.</summary>
    public string? Query { get; init; }
}

/// <summary><c>DeviceKey</c> is there only when the request had no known key.</summary>
public sealed record SaveBuildDto(
    string BuildId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? DeviceKey = null);
