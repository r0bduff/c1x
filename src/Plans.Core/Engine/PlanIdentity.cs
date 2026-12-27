using Plans.Core.Results;

namespace Plans.Core.Engine;

/// <summary>Whether a plan can be configured yet (design doc §5.1).</summary>
public enum PlanStatus
{
    /// <summary>Listed and configurable.</summary>
    Live,

    /// <summary>Built but not released: absent from the live site, served where unreleased plans are shown (CR-20).</summary>
    Coming,
}

/// <summary>Who may use a plan. Recorded now, unenforced until accounts exist (epic non-goals).</summary>
public enum PlanAccess
{
    Free,
    Paid,
}

/// <summary>Whether a plan has been built and tested (CR-33).</summary>
public enum PlanBuild
{
    FirstBuild = 1,
    BuiltAndTested,
}

/// <summary>Where a plan's project lives; the front end shows the display name (CR-24).</summary>
public enum PlanArea
{
    GarageAndHome,
    Workshop,
    GardenAndYard,
}

/// <summary>How much woodworking a plan asks of the builder (CR-24).</summary>
public enum PlanSkill
{
    Beginner,
    BeginnerPlus,
    Intermediate,
}

/// <summary>
/// Who a plan is (ST-05 Req 1). <see cref="Id"/> and <see cref="Version"/> together name one
/// immutable plan version (design doc §5.7): a change that alters outputs is a new version, and
/// old versions stay registered so saved builds regenerate on the version they were made with.
/// </summary>
public sealed record PlanIdentity
{
    /// <summary>kebab-case, e.g. <c>tote-wall</c>. Used in URLs.</summary>
    public required string Id { get; init; }

    /// <summary>1, 2, …: the catalog refuses anything below 1 at startup.</summary>
    public required int Version { get; init; }

    /// <summary>Display name, e.g. "Tote storage wall".</summary>
    public required string Name { get; init; }

    /// <summary>Direction from the model centre toward the camera. The viewer sets the distance.</summary>
    public Vec3 DefaultView { get; init; } = new(0.6m, 0.35m, 1m);

    public required PlanStatus Status { get; init; }

    public required PlanAccess Access { get; init; }

    /// <summary>Display grouping, e.g. "Storage".</summary>
    public required string Category { get; init; }

    /// <summary>One plain-text line for the plan's card, 1 to <see cref="MaxSummaryLength"/> characters (CR-17).</summary>
    public required string Summary { get; init; }

    public const int MaxSummaryLength = 140;

    /// <summary>True when the build hangs from the wall (CR-32).</summary>
    public bool WallHung { get; init; }

    public const string WallHungNotice =
        "Check that your wall, studs and fasteners can hold this build and everything you put on it. C1X doesn't rate or promise how much any build holds.";

    public required PlanArea Area { get; init; }

    /// <summary>Full price in US cents, required for paid plans and null for free plans (CR-33).</summary>
    public int? PriceCents { get; init; }

    public const int MinPriceCents = 100;
    public const int MaxPriceCents = 99_900;

    public required PlanBuild Build { get; init; }

    /// <summary>What the catalog charges now. First-build prices round half a cent up.</summary>
    public int? PriceNowCents => Build == PlanBuild.FirstBuild ? (PriceCents + 1) / 2 : PriceCents;

    public IReadOnlyList<PlanInclude> Includes { get; init; } = [];

    public PlanCaution? Caution { get; init; }

    public required PlanSkill Skill { get; init; }

    /// <summary>How long the build takes, as one plain phrase of 1 to <see cref="MaxTimeLength"/> characters, e.g. "One weekend" (CR-24).</summary>
    public required string Time { get; init; }

    public const int MaxTimeLength = 40;

    /// <summary>
    /// Released means live (EP-Paid-Plans/ST-01, PA-D12). Only released plans are served on the live site; what a
    /// paid one gives away is the paid check's job (<see cref="PlanEngine"/>).
    /// </summary>
    public bool IsReleased => Status == PlanStatus.Live;

    /// <summary>Where the plan sits in the plans list; lowest first (CR-17).</summary>
    public required int Position { get; init; }

    /// <summary>The first version whose steps describe their pictures (PE-D40); null while none does.</summary>
    public int? PicturesFrom { get; init; }

    /// <summary><c>id@version</c>, e.g. <c>tote-wall@1</c>: how plans are named in messages and logs.</summary>
    public override string ToString() => $"{Id}@{Version}";
}
