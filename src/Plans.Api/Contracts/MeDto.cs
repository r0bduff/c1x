namespace Plans.Api.Contracts;

/// <summary>What a device holds (EP-Paid-Plans/ST-01 Req 6).</summary>
public sealed record MeDto(IReadOnlyList<MePlanDto> Plans, IReadOnlyList<MeBuildDto> Builds);

/// <summary>One bought plan and its order number.</summary>
public sealed record MePlanDto(string PlanId, string OrderNumber);

public sealed record MeBuildDto(
    string BuildId, string PlanId, int Version, string Query, BuildProgressDto Progress, DateTimeOffset Updated);

public sealed record BuildProgressDto(IReadOnlyList<string> Have, IReadOnlyList<int> Done, int Last);
