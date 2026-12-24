using System.Text.Json.Serialization;
using Plans.Core.Inputs;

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

/// <summary>The size to move a build to (DF-010).</summary>
public sealed record ChangeBuildRequest
{
    /// <summary>The plan page's address query; empty for the default build.</summary>
    public string? Query { get; init; }

    /// <summary>True clears the finished steps and shopping ticks. Without it, a build that has any answers 409.</summary>
    public bool StartOver { get; init; }
}

/// <summary>Progress, and the size it was made at: the <c>version</c>, <c>query</c> and <c>revision</c> of the build it belongs to.</summary>
public sealed record SaveProgressRequest
{
    public IReadOnlyList<string>? Have { get; init; }
    public IReadOnlyList<int>? Done { get; init; }
    public int Last { get; init; }
    public int Revision { get; init; }
    public int? Version { get; init; }
    public string? Query { get; init; }
}

/// <summary><c>DeviceKey</c> is there only when the request had no known key.</summary>
public sealed record SaveBuildDto(
    string BuildId,
    int Revision,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? DeviceKey = null);

/// <summary>Configure's body plus the email to send the PDF to (EP-Builds-and-Guide/ST-12). A class, like the save's.</summary>
public sealed class PdfEmailRequest
{
    /// <summary>Needed for a free plan; ignored for a paid one, whose PDF goes to its buyer.</summary>
    public string? Email { get; init; }

    /// <summary>The plan version to use; null (or left out) means the latest.</summary>
    public int? Version { get; init; }

    [JsonConverter(typeof(InputValuesConverter))]
    public IReadOnlyDictionary<string, string>? Inputs { get; init; }

    [JsonConverter(typeof(GroupValuesConverter))]
    public IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>? Groups { get; init; }

    public RawInputs ToRawInputs() => new ConfigureRequest { Inputs = Inputs, Groups = Groups }.ToRawInputs();
}

/// <summary>A free plan's build, so the page can offer the download; empty for a paid plan.</summary>
public sealed record PdfEmailDto(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? BuildId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? DeviceKey = null);
