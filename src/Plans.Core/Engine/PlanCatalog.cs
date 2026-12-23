using Plans.Core.Inputs;
using Plans.Core.Reference;

namespace Plans.Core.Engine;

/// <summary>
/// The registered plans (ST-05 Req 4). Built once at startup from every <see cref="IPlanGenerator"/>
/// the app registers; after that it only answers lookups.
/// </summary>
/// <remarks>
/// Registration checks every plan and refuses to start if any is broken, so a bad plan fails the
/// deploy (and its tests), never a user's request. All problems are reported together, each
/// starting with the plan's <c>id@version</c>.
/// </remarks>
public sealed class PlanCatalog : IPlanCatalog
{
    // id → versions, highest first. Ordinal: ids are exact and case-sensitive, like URLs.
    private readonly SortedDictionary<string, IPlanGenerator[]> _byId = new(StringComparer.Ordinal);

    // CR-20 Req 4: UAT only. When false, a plan that isn't released isn't there at all.
    private readonly bool _showUnreleased;

    // CR-45: the paid plans switched on by id (Plans:Released).
    private readonly HashSet<string> _released;

    /// <exception cref="InvalidOperationException">
    /// A plan is broken: an id that isn't kebab-case, a version below 1, an <c>id@version</c>
    /// registered twice, a schema that fails its self-check (ST-04), a catalog ref to a catalog
    /// the engine can't serve (<see cref="ReferenceCatalogs"/>), bad showcase presets (CR-10) or bad views (CR-15).
    /// </exception>
    public PlanCatalog(IEnumerable<IPlanGenerator> plans, IEnumerable<PlanIdentity>? announced = null, bool showUnreleased = false,
        IEnumerable<string>? released = null)
    {
        _showUnreleased = showUnreleased;
        _released = new HashSet<string>(released ?? [], StringComparer.Ordinal);
        ArgumentNullException.ThrowIfNull(plans);
        var registered = plans.ToList();
        var teasers = (announced ?? []).ToList();

        var problems = new List<string>();
        foreach (var plan in registered)
            problems.AddRange(ProblemsWith(plan).Select(problem => $"{Name(plan)}: {problem}"));

        foreach (var teaser in teasers)
        {
            var name = teaser is null ? "(unnamed announced plan)" : $"{teaser.Id} (announced)";
            var found = teaser is null ? ["the plan itself is null."] : AnnouncedProblems(teaser, registered);
            problems.AddRange(found.Select(problem => $"{name}: {problem}"));
        }

        foreach (var repeated in teasers.Where(t => t is not null).GroupBy(t => t.Id, StringComparer.Ordinal).Where(g => g.Count() > 1))
            problems.Add($"{repeated.Key} (announced): announced more than once.");

        foreach (var duplicate in registered
            .Where(p => p?.Identity is not null)
            .GroupBy(p => (p.Identity.Id, p.Identity.Version))
            .Where(g => g.Count() > 1))
            problems.Add($"{Name(duplicate.First())}: registered more than once ({duplicate.Count()} times).");

        if (problems.Count > 0)
            throw new InvalidOperationException(
                "The plan catalog can't start, because some plans are broken:" + Environment.NewLine +
                string.Join(Environment.NewLine, problems.Select(p => "- " + p)));

        foreach (var versions in registered.GroupBy(p => p.Identity.Id, StringComparer.Ordinal))
            _byId[versions.Key] = [.. versions.OrderByDescending(p => p.Identity.Version)];

        // CR-24, CR-20 Req 3: announced plans have no generator, so they are never listed or served.
        _listed = [.. List().Select(plan => plan.Identity)
            .OrderBy(identity => identity.Position).ThenBy(identity => identity.Id, StringComparer.Ordinal)];
    }

    private readonly IReadOnlyList<PlanIdentity> _listed;

    public IReadOnlyList<PlanIdentity> Listed() => _listed;

    // Latest served version: an unreleased newer version doesn't hide a released older one.
    public IReadOnlyList<IPlanGenerator> List() =>
        [.. _byId.Values.Select(versions => versions.FirstOrDefault(Served)).OfType<IPlanGenerator>()];

    public IPlanGenerator? Get(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _byId.TryGetValue(id, out var versions) ? versions.FirstOrDefault(Served) : null;
    }

    public IPlanGenerator? Get(string id, int version)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _byId.TryGetValue(id, out var versions)
            && versions.FirstOrDefault(p => p.Identity.Version == version) is { } plan && Served(plan) ? plan : null;
    }

    // CR-20 Req 5: the one place the released check lives, so no endpoint can forget it.
    // CR-45 Req 1: a live paid plan also needs its id switched on.
    private bool Served(IPlanGenerator plan) => _showUnreleased
        || (plan.Identity.IsReleased && (plan.Identity.Access == PlanAccess.Free || _released.Contains(plan.Identity.Id)));

    private static IEnumerable<string> ProblemsWith(IPlanGenerator plan)
    {
        if (plan is null)
        {
            yield return "the plan itself is null.";
            yield break;
        }

        // No early exits below: every problem with the plan is reported in one go.
        if (plan.Identity is not { } identity)
            yield return "Identity is null.";
        else
        {
            foreach (var problem in IdentityProblems(identity))
                yield return problem;
        }

        if (plan.Schema is not { } schema)
            yield return "Schema is null.";
        else
        {
            foreach (var problem in schema.Check())
                yield return $"input \"{problem.InputKey}\": {problem.Message}";

            foreach (var (key, catalogRef) in CatalogRefs(schema))
                if (!ReferenceCatalogs.IsSupported(catalogRef.Catalog))
                    yield return UnsupportedCatalog(key, catalogRef.Catalog);
        }

        // Checked here, so a bad id fails the deploy rather than every configure call.
        if (plan.StockIds is null)
            yield return "StockIds is null.";
        else
        {
            if (plan.StockIds.Any(string.IsNullOrWhiteSpace))
                yield return "StockIds has an empty entry.";

            foreach (var repeated in plan.StockIds.Where(id => !string.IsNullOrWhiteSpace(id))
                .GroupBy(id => id, StringComparer.Ordinal).Where(g => g.Count() > 1))
                yield return $"StockIds lists \"{repeated.Key}\" more than once.";
        }

        if (plan.Questions.Count > PlanQuestion.MaxPerPlan)
            yield return $"Questions has {plan.Questions.Count} entries; the most is {PlanQuestion.MaxPerPlan}.";

        foreach (var problem in ShowcaseProblems(plan))
            yield return problem;

        foreach (var problem in ViewProblems(plan))
            yield return problem;
    }

    private static IEnumerable<string> IdentityProblems(PlanIdentity identity)
    {
        if (!IsKebabCase(identity.Id))
            yield return $"Id \"{identity.Id}\" must be kebab-case: lowercase words of letters and digits joined by single hyphens, starting with a letter.";

        if (identity.Version < 1)
            yield return $"Version must be 1 or more (is {identity.Version}).";

        // Shown wherever plans are listed, so a blank one is a broken plan.
        if (string.IsNullOrWhiteSpace(identity.Name))
            yield return "Name is empty.";

        if (string.IsNullOrWhiteSpace(identity.Category))
            yield return "Category is empty.";

        if (string.IsNullOrWhiteSpace(identity.Summary) || identity.Summary.Length > PlanIdentity.MaxSummaryLength)
            yield return $"Summary needs 1 to {PlanIdentity.MaxSummaryLength} characters (is {identity.Summary?.Length ?? 0}).";

        if (!Enum.IsDefined(identity.Area))
            yield return "Area isn't garage-and-home, workshop or garden-and-yard.";

        if (!Enum.IsDefined(identity.Skill))
            yield return "Skill isn't beginner, beginner-plus or intermediate.";

        if (string.IsNullOrWhiteSpace(identity.Time) || identity.Time.Length > PlanIdentity.MaxTimeLength)
            yield return $"Time needs 1 to {PlanIdentity.MaxTimeLength} characters (is {identity.Time?.Length ?? 0}).";

        if (identity.Access == PlanAccess.Free && identity.PriceCents is not null)
            yield return $"A free plan has no price (is {identity.PriceCents} cents).";

        if (identity.Access == PlanAccess.Paid && identity.PriceCents is not (>= PlanIdentity.MinPriceCents and <= PlanIdentity.MaxPriceCents))
            yield return $"A paid plan needs a price of {PlanIdentity.MinPriceCents} to {PlanIdentity.MaxPriceCents} cents (is {identity.PriceCents?.ToString() ?? "missing"}).";

        if (!Enum.IsDefined(identity.Build))
            yield return "Build must be FirstBuild or BuiltAndTested.";

        if (identity.WallHung && identity.Caution is null)
            yield return "A wall-hung plan needs a Caution.";

        if (identity.Caution is { } caution && (string.IsNullOrWhiteSpace(caution.Title)
            || caution.Items is not { Count: >= 1 and <= PlanCaution.MaxItems }
            || caution.Items.Any(string.IsNullOrWhiteSpace)))
            yield return $"Caution needs a title and 1 to {PlanCaution.MaxItems} nonempty items.";

        if (identity.Includes.Any(item => string.IsNullOrWhiteSpace(item.Text)
            || (item.Count is null && string.IsNullOrWhiteSpace(item.Figure))))
            yield return "Includes needs a figure and a text in every entry.";
    }

    /// <summary>CR-17 Req 2: announced plans are teasers: the same identity checks, always coming, never sharing an id.</summary>
    private static IEnumerable<string> AnnouncedProblems(PlanIdentity teaser, List<IPlanGenerator> registered)
    {
        foreach (var problem in IdentityProblems(teaser))
            yield return problem;

        if (teaser.Status != PlanStatus.Coming)
            yield return "An announced plan must have status Coming.";

        if (registered.Any(p => p?.Identity?.Id == teaser.Id))
            yield return $"Id \"{teaser.Id}\" is already used by a registered plan.";
    }

    /// <summary>
    /// CR-15 Req 2. Whether a view's height marks point at a real table of lengths needs a
    /// configure, so the registered-plans view test checks that, not registration.
    /// </summary>
    private static IEnumerable<string> ViewProblems(IPlanGenerator plan)
    {
        if (plan.Views is not { } views)
        {
            yield return "Views is null.";
            yield break;
        }

        if (views.Count > PlanView.MaxPerPlan)
            yield return $"Views has {views.Count} views; the most is {PlanView.MaxPerPlan}.";

        for (var i = 0; i < views.Count; i++)
        {
            if (views[i] is not { } view)
            {
                yield return $"view {i + 1} is null.";
                continue;
            }

            if (!IsViewId(view.Id))
                yield return $"view {i + 1} needs an id of 1 to {PlanView.MaxIdLength} characters: lowercase letters, digits and hyphens, starting with a letter (is \"{view.Id}\").";

            if (string.IsNullOrWhiteSpace(view.Title) || view.Title.Length > PlanView.MaxTitleLength)
                yield return $"view \"{view.Id}\" needs a title of 1 to {PlanView.MaxTitleLength} characters (is \"{view.Title}\").";

            if (!Enum.IsDefined(view.Direction))
                yield return $"view \"{view.Id}\" has a direction that isn't front, back, left or right.";

            if (view.HeightMarks is { } marks && (string.IsNullOrWhiteSpace(marks.Table) || string.IsNullOrWhiteSpace(marks.Column)))
                yield return $"view \"{view.Id}\" has height marks without both a table key and a column.";
        }

        foreach (var repeated in views.Where(v => v?.Id is not null)
            .GroupBy(v => v.Id, StringComparer.Ordinal).Where(g => g.Count() > 1))
            yield return $"view id \"{repeated.Key}\" is used more than once.";
    }

    private static bool IsViewId(string? id) =>
        !string.IsNullOrEmpty(id)
        && id.Length <= PlanView.MaxIdLength
        && char.IsAsciiLetterLower(id[0])
        && id.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');

    /// <summary>
    /// CR-10 Req 1–2. Whether a preset's values configure exactly needs the reference data, so
    /// the preset test checks that, not registration.
    /// </summary>
    private static IEnumerable<string> ShowcaseProblems(IPlanGenerator plan)
    {
        if (plan.Showcase is not { } presets)
        {
            yield return "Showcase is null.";
            yield break;
        }

        if (presets.Count > ShowcasePreset.MaxPerPlan)
            yield return $"Showcase has {presets.Count} presets; the most is {ShowcasePreset.MaxPerPlan}.";

        for (var i = 0; i < presets.Count; i++)
        {
            if (presets[i] is not { } preset)
            {
                yield return $"showcase preset {i + 1} is null.";
                continue;
            }

            if (string.IsNullOrWhiteSpace(preset.Name) || preset.Name.Length > ShowcasePreset.MaxNameLength)
                yield return $"showcase preset {i + 1} needs a name of 1 to {ShowcasePreset.MaxNameLength} characters (is \"{preset.Name}\").";
            else if (preset.Name != preset.Name.Trim())
                // It would be served as written and look out of line on the home page.
                yield return $"showcase preset {i + 1} has spaces at the start or end of its name (\"{preset.Name}\").";

            if (preset.Inputs is null)
            {
                yield return $"showcase preset \"{preset.Name}\" has no inputs (use an empty set for the defaults).";
                continue;
            }

            foreach (var (key, value) in preset.Inputs)
            {
                // A null schema is already reported, and leaves nothing to check keys against.
                if (plan.Schema is { } schema)
                {
                    if (!schema.TryGet(key, out var input))
                        yield return $"showcase preset \"{preset.Name}\" sets \"{key}\", which isn't an input of this plan.";
                    else if (input is RepeatingGroupInput)
                        yield return $"showcase preset \"{preset.Name}\" sets \"{key}\", a repeating group, which can't be preset.";
                }

                // The normalizer reads blank as "not sent" and uses the default without a notice,
                // so the preset test could never catch it.
                if (string.IsNullOrWhiteSpace(value))
                    yield return $"showcase preset \"{preset.Name}\" gives \"{key}\" no value (leave the key out for the default).";
            }
        }

        // Ignoring case and outer spaces: "Small" and "small " would read as the same choice.
        foreach (var repeated in presets.Where(p => !string.IsNullOrWhiteSpace(p?.Name))
            .GroupBy(p => p.Name.Trim(), StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
            yield return $"showcase preset name \"{repeated.Key}\" is used more than once.";
    }

    /// <summary>The problem text for a catalog ref the engine can't serve (also used by <see cref="PlanEngine"/>).</summary>
    internal static string UnsupportedCatalog(string inputKey, string? catalog) =>
        $"input \"{inputKey}\" names catalog \"{catalog}\", which the engine can't supply (only \"{ReferenceCatalogs.Totes}\").";

    /// <summary>Every catalog-ref input, top level and inside repeating groups (as <c>group[].field</c>).</summary>
    internal static IEnumerable<(string Key, CatalogRefInput Input)> CatalogRefs(InputSchema schema)
    {
        foreach (var input in schema.Inputs)
        {
            if (input is CatalogRefInput catalogRef)
                yield return (input.Key, catalogRef);
            else if (input is RepeatingGroupInput group)
                foreach (var item in group.Items.OfType<CatalogRefInput>())
                    yield return ($"{group.Key}[].{item.Key}", item);
        }
    }

    private static string Name(IPlanGenerator? plan) =>
        plan?.Identity is { } identity ? identity.ToString() : "(unnamed plan)";

    private static bool IsKebabCase(string? id) =>
        !string.IsNullOrEmpty(id)
        && char.IsAsciiLetterLower(id[0])
        && id[^1] != '-'
        && !id.Contains("--", StringComparison.Ordinal)
        && id.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');
}
