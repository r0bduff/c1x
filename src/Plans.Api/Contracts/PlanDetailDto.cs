using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;

namespace Plans.Api.Contracts;

/// <summary>
/// One plan, ready to build its form (ST-08 Req 2): the latest version's identity, every input,
/// the options of each catalog its inputs pick from and its showcase presets (CR-10).
/// </summary>
public sealed record PlanDetailDto(
    string Id,
    int Version,
    string Name,
    PlanStatus Status,
    PlanAccess Access,
    string Category,
    IReadOnlyList<InputDto> Inputs,
    CatalogsDto Catalogs,
    IReadOnlyList<ShowcasePresetDto> Showcase)
{
    public static PlanDetailDto From(IPlanGenerator plan, IReferenceDataProvider referenceData)
    {
        var identity = plan.Identity;
        return new(identity.Id, identity.Version, identity.Name, identity.Status, identity.Access, identity.Category,
            [.. plan.Schema.Inputs.Select(InputDto.From)],
            CatalogsDto.For(plan.Schema, referenceData),
            [.. plan.Showcase.Select(ShowcasePresetDto.From)]);
    }
}

/// <summary>
/// An example build of the plan (CR-10): a name to show and the inputs to configure it with, in
/// the same form <c>configure</c> takes them. Inputs left out take their default.
/// </summary>
public sealed record ShowcasePresetDto(string Name, IReadOnlyDictionary<string, string> Inputs)
{
    public static ShowcasePresetDto From(ShowcasePreset preset) => new(preset.Name, preset.Inputs);
}

/// <summary>
/// The options of each catalog the plan's inputs pick from (top level or inside a group); a
/// catalog the plan doesn't use is null. Totes are the only catalog today (ST-05 Question 1).
/// </summary>
public sealed record CatalogsDto(IReadOnlyList<ToteOptionDto>? Totes)
{
    /// <remarks>
    /// The same ids configure accepts (<c>PlanEngine</c>): the active totes, then any of the
    /// plan's own default totes that have since been retired. Configure keeps using a retired
    /// default (so shared URLs still work), so the form must still be able to show it.
    /// </remarks>
    public static CatalogsDto For(InputSchema schema, IReferenceDataProvider referenceData)
    {
        var toteRefs = schema.Inputs
            .SelectMany(input => input is RepeatingGroupInput group ? group.Items : [input])
            .OfType<CatalogRefInput>()
            .Where(input => input.Catalog == ReferenceCatalogs.Totes)
            .ToList();
        if (toteRefs.Count == 0)
            return new(Totes: null);

        var active = referenceData.ActiveTotes();
        var retiredDefaults = toteRefs
            .Select(input => input.Default)
            .Distinct(StringComparer.Ordinal)
            .Where(id => active.All(tote => tote.Id != id))
            .Select(referenceData.ToteById)
            .OfType<ToteSpec>();

        return new([.. active.Concat(retiredDefaults).Select(ToteOptionDto.From)]);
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
