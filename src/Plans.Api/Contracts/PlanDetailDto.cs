using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;

namespace Plans.Api.Contracts;

/// <summary>
/// One plan, ready to build its form (ST-08 Req 2): the latest version's identity, every input
/// and the options of each catalog its inputs pick from.
/// </summary>
public sealed record PlanDetailDto(
    string Id,
    int Version,
    string Name,
    PlanStatus Status,
    PlanAccess Access,
    string Category,
    IReadOnlyList<InputDto> Inputs,
    CatalogsDto Catalogs)
{
    public static PlanDetailDto From(IPlanGenerator plan, IReferenceDataProvider referenceData)
    {
        var identity = plan.Identity;
        return new(identity.Id, identity.Version, identity.Name, identity.Status, identity.Access, identity.Category,
            [.. plan.Schema.Inputs.Select(InputDto.From)],
            CatalogsDto.For(plan.Schema, referenceData));
    }
}

/// <summary>
/// The active options of each catalog the plan's inputs pick from (top level or inside a group).
/// A catalog the plan doesn't use is null. Totes are the only catalog today (ST-05 Question 1).
/// </summary>
public sealed record CatalogsDto(IReadOnlyList<ToteOptionDto>? Totes)
{
    public static CatalogsDto For(InputSchema schema, IReferenceDataProvider referenceData)
    {
        var usesTotes = schema.Inputs
            .SelectMany(input => input is RepeatingGroupInput group ? group.Items : [input])
            .OfType<CatalogRefInput>()
            .Any(input => input.Catalog == ReferenceCatalogs.Totes);

        return new(usesTotes ? [.. referenceData.ActiveTotes().Select(ToteOptionDto.From)] : null);
    }
}

/// <summary>A tote model the user can pick (ST-08 Req 2). Lengths in decimal inches.</summary>
public sealed record ToteOptionDto(
    string Id,
    string DisplayName,
    string Brand,
    string Store,
    bool Verified,
    decimal RimWidth,
    decimal Depth,
    decimal HeightWithLid,
    decimal LipHeight)
{
    public static ToteOptionDto From(ToteSpec tote) => new(
        tote.Id, tote.DisplayName, tote.Brand, tote.Store, tote.Verified,
        tote.RimWidth, tote.Depth, tote.HeightWithLid, tote.LipHeight);
}
