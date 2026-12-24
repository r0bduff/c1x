using System.Globalization;
using System.Text.Json.Serialization;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Api.Contracts;

/// <summary>
/// One plan, ready to build its form (ST-08 Req 2): the latest version's identity, every input,
/// the options of each catalog its inputs pick from and its showcase presets (CR-10) and the views it can be drawn in (CR-15).
/// </summary>
public sealed record PlanDetailDto(
    string Id,
    int Version,
    string Name,
    PlanStatus Status,
    PlanAccess Access,
    string Category,
    string Summary,
    PlanArea Area,
    PlanBuild Build,
    PlanSkill Skill,
    string SkillText,
    string Time,
    bool Released,
    IReadOnlyList<InputDto> Inputs,
    IReadOnlyList<InputGroupDto> Groups,
    CatalogsDto Catalogs,
    IReadOnlyList<ShowcasePresetDto> Showcase,
    IReadOnlyList<PlanViewDto> Views,
    IReadOnlyList<CommonSizeDto> CommonSizes,
    IReadOnlyList<string> PriceNotes,
    IReadOnlyList<PlanIncludeDto> Includes)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? PriceCents { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? PriceNowCents { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PlanCaution? Caution { get; init; }

    /// <summary>Whether the build hangs from the wall. Defaults to false.</summary>
    public bool WallHung { get; init; }

    /// <summary>The shared notice included when the build hangs from the wall.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? WallHungNotice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ShortName { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<PlanToolDto>? Tools { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<FinishingNoteDto>? Finishing { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<PlanQuestionDto>? Questions { get; init; }

    /// <summary>Paid plans only (EP-Paid-Plans/ST-01): true when this device owns the plan.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Owned { get; init; }

    public static PlanDetailDto From(IPlanGenerator plan, IReferenceDataProvider referenceData, PlanEngine engine)
    {
        var identity = plan.Identity;
        return new(identity.Id, identity.Version, identity.Name, identity.Status, identity.Access, identity.Category, identity.Summary,
            identity.Area, identity.Build, identity.Skill, DisplayText.For(identity.Skill), identity.Time, identity.IsReleased,
            [.. plan.Schema.Inputs.Select(InputDto.From)],
            [.. plan.Schema.Groups.Select(g => new InputGroupDto(g.Name, g.Collapsed))],
            CatalogsDto.For(plan.Schema, referenceData),
            [.. plan.Showcase.Select(ShowcasePresetDto.From)],
            [.. plan.Views.Select(PlanViewDto.From)],
            [.. plan.CommonSizes.Select(CommonSizeDto.From)],
            identity.Build == PlanBuild.FirstBuild ? ["New project discount: half off until we've built it ourselves or 5 customers have."] : [],
            IncludesFor(identity, engine))
        {
            PriceCents = identity.PriceCents,
            PriceNowCents = identity.PriceNowCents,
            Caution = identity.Caution,
            WallHung = identity.WallHung,
            WallHungNotice = identity.WallHung ? PlanIdentity.WallHungNotice : null,
            ShortName = plan.ShortName,
            Tools = plan.Tools.Count == 0 ? null : [.. plan.Tools.Select(t => new PlanToolDto(t.Name, t.Use, t.Needed) { Cheaper = t.Cheaper })],
            Finishing = plan.Finishing.Count == 0 ? null : [.. plan.Finishing.Select(f => new FinishingNoteDto(f.Title, f.Text))],
            Questions = plan.Questions.Count == 0 ? null : [.. plan.Questions.Select(q => new PlanQuestionDto(q.Question, q.Answer))],
        };
    }

    private static IReadOnlyList<PlanIncludeDto> IncludesFor(PlanIdentity identity, PlanEngine engine)
    {
        var build = identity.Includes.Any(item => item.Count.HasValue)
            ? engine.Configure(identity.Id, identity.Version, RawInputs.Empty).Result
                ?? throw new InvalidOperationException($"{identity}: Includes needs a valid default build.")
            : null;

        return [.. identity.Includes.Select(item => new PlanIncludeDto(item.Count switch
        {
            PlanIncludeCount.Steps => build!.Steps.Count.ToString(CultureInfo.InvariantCulture),
            PlanIncludeCount.Parts => build!.Parts.Count(part => part.Role == PartRole.Cut).ToString(CultureInfo.InvariantCulture),
            null => item.Figure!,
            _ => throw new InvalidOperationException($"{identity}: Includes has an unknown count."),
        }, item.Text))];
    }
}

/// <summary>A figure and its caption in the buy panel.</summary>
public sealed record PlanIncludeDto(string Figure, string Text);

/// <summary>
/// A size to start from on the plan page (CR-26): <c>label</c> is the pill's text, <c>inputs</c> only
/// the inputs that make the size (the page keeps every other value), in the form <c>configure</c> takes.
/// </summary>
public sealed record CommonSizeDto(string Name, string Label, IReadOnlyDictionary<string, string> Inputs)
{
    public static CommonSizeDto From(CommonSize size) => new(size.Name, size.Label, size.Inputs);
}

/// <summary>A form section, in form order; a collapsed one starts tucked under "More options" (CR-19).</summary>
public sealed record InputGroupDto(string Name, bool Collapsed);

/// <summary>
/// An example build of the plan (CR-10): a name to show and the inputs to configure it with, in
/// the same form <c>configure</c> takes them. Inputs left out take their default.
/// </summary>
public sealed record ShowcasePresetDto(string Name, IReadOnlyDictionary<string, string> Inputs)
{
    public static ShowcasePresetDto From(ShowcasePreset preset) => new(preset.Name, preset.Inputs);
}

/// <summary>A flat view the plan can be drawn in (CR-15). <c>HeightMarks</c> is null when the view has none.</summary>
public sealed record PlanViewDto(string Id, string Title, ViewDirection Direction, bool ShowReference, ViewHeightMarksDto? HeightMarks)
{
    public static PlanViewDto From(PlanView view) => new(view.Id, view.Title, view.Direction, view.ShowReference,
        view.HeightMarks is { } marks ? new(marks.Table, marks.Column) : null);
}

/// <summary>Where a view's height marks come from: a table summary value's key and its column of lengths.</summary>
public sealed record ViewHeightMarksDto(string Table, string Column);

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
