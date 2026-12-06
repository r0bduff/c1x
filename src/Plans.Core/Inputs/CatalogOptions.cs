namespace Plans.Core.Inputs;

/// <summary>
/// The ids each catalog currently offers (e.g. <c>totes → greenmade-27</c>), supplied at
/// normalization time. Core never reads the database itself: the caller looks these up and
/// passes them in as plain values.
/// </summary>
public sealed class CatalogOptions
{
    private readonly Dictionary<string, HashSet<string>> _ids;

    /// <summary>No catalogs: fine for a schema with no catalog-ref inputs.</summary>
    public static CatalogOptions Empty { get; } = new(new Dictionary<string, IEnumerable<string>>());

    public CatalogOptions(IReadOnlyDictionary<string, IEnumerable<string>> idsByCatalog)
    {
        ArgumentNullException.ThrowIfNull(idsByCatalog);
        _ids = idsByCatalog.ToDictionary(
            pair => pair.Key,
            pair => new HashSet<string>(pair.Value, StringComparer.Ordinal),
            StringComparer.Ordinal);
    }

    /// <summary>True when ids for <paramref name="catalog"/> were supplied (even if there are none).</summary>
    public bool Has(string catalog) => _ids.ContainsKey(catalog);

    /// <summary>True when <paramref name="catalog"/> offers <paramref name="id"/> (exact, case-sensitive).</summary>
    public bool Contains(string catalog, string id) => _ids.TryGetValue(catalog, out var ids) && ids.Contains(id);
}
