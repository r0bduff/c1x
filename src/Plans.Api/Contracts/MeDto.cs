namespace Plans.Api.Contracts;

/// <summary>What a device holds (EP-Paid-Plans/ST-01 Req 6).</summary>
public sealed record MeDto(IReadOnlyList<MePlanDto> Plans);

/// <summary>One bought plan and its order number.</summary>
public sealed record MePlanDto(string PlanId, string OrderNumber);
