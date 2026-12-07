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

    /// <exception cref="InvalidOperationException">
    /// A plan is broken: an id that isn't kebab-case, a version below 1, an <c>id@version</c>
    /// registered twice, a schema that fails its self-check (ST-04), or a catalog ref to a catalog
    /// the engine can't serve (<see cref="ReferenceCatalogs"/>).
    /// </exception>
    public PlanCatalog(IEnumerable<IPlanGenerator> plans)
    {
        ArgumentNullException.ThrowIfNull(plans);
        var registered = plans.ToList();

        var problems = new List<string>();
        foreach (var plan in registered)
            problems.AddRange(ProblemsWith(plan).Select(problem => $"{Name(plan)}: {problem}"));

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
    }

    public IReadOnlyList<IPlanGenerator> List() => [.. _byId.Values.Select(versions => versions[0])];

    public IPlanGenerator? Get(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _byId.TryGetValue(id, out var versions) ? versions[0] : null;
    }

    public IPlanGenerator? Get(string id, int version)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _byId.TryGetValue(id, out var versions)
            ? versions.FirstOrDefault(p => p.Identity.Version == version)
            : null;
    }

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
            if (!IsKebabCase(identity.Id))
                yield return $"Id \"{identity.Id}\" must be kebab-case: lowercase words of letters and digits joined by single hyphens, starting with a letter.";

            if (identity.Version < 1)
                yield return $"Version must be 1 or more (is {identity.Version}).";

            // Shown wherever plans are listed, so a blank one is a broken plan.
            if (string.IsNullOrWhiteSpace(identity.Name))
                yield return "Name is empty.";

            if (string.IsNullOrWhiteSpace(identity.Category))
                yield return "Category is empty.";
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
