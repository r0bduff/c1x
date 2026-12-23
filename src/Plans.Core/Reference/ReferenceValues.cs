using System.Collections.ObjectModel;

namespace Plans.Core.Reference;

/// <summary>
/// The reference data one configure call resolved (ST-05 Req 3): the tote spec behind each
/// catalog-ref input, and the spec of every stock the plan declares. It is passed to the plan,
/// which reads reference data only through it, and returned with the result as the
/// <b>reference snapshot</b> (PE-D12), so a saved build can regenerate from exactly these values
/// even after the catalog changes.
/// </summary>
/// <remarks>
/// Both maps enumerate in ordinal key order, so the snapshot serializes the same way every time.
/// </remarks>
public sealed class ReferenceValues
{
    /// <summary>Nothing resolved: a plan with no catalog refs and no stock, or a custom tote.</summary>
    public static ReferenceValues Empty { get; } = new([], []);

    /// <param name="totes">Tote specs by input key: <c>tote</c>, or <c>group[i].field</c> for a group item's field.</param>
    /// <param name="stock">Stock specs by stock id.</param>
    /// <exception cref="ArgumentException">A key appears twice.</exception>
    public ReferenceValues(
        IEnumerable<KeyValuePair<string, ToteSpec>> totes,
        IEnumerable<KeyValuePair<string, StockSpec>> stock,
        IEnumerable<KeyValuePair<string, ToolSpec>>? tools = null)
    {
        Totes = Sorted(totes, nameof(totes));
        Stock = Sorted(stock, nameof(stock));
        Tools = Sorted(tools ?? [], nameof(tools));
        Choices = new ReadOnlyDictionary<string, CatalogChoice>(
            Totes.ToDictionary(pair => pair.Key, pair => CatalogChoice.For(pair.Value), StringComparer.Ordinal));
    }

    /// <summary>
    /// The chosen row and its written-out facts for each catalog input that chose a row (CR-34), by
    /// input key. A custom or hidden input has no entry. Derived from <see cref="Totes"/>, so the same keys.
    /// </summary>
    public IReadOnlyDictionary<string, CatalogChoice> Choices { get; }

    /// <summary>
    /// Tote specs by the key of the catalog-ref input that chose them. An input set to
    /// <c>custom</c>, or hidden, has no entry: its sizes are ordinary inputs.
    /// </summary>
    public IReadOnlyDictionary<string, ToteSpec> Totes { get; }

    /// <summary>Stock specs by stock id: every id the plan declares in <c>StockIds</c>.</summary>
    public IReadOnlyDictionary<string, StockSpec> Stock { get; }

    /// <summary>Tool specs by id: every tool the plan declares in <c>ToolIds</c>.</summary>
    public IReadOnlyDictionary<string, ToolSpec> Tools { get; }

    /// <summary>The tote chosen by catalog-ref input <paramref name="inputKey"/>.</summary>
    /// <exception cref="InvalidOperationException">
    /// No tote was resolved for that key: it is <c>custom</c>, hidden, or not a tote input. A bug in
    /// the plan, which should check <c>GetCatalogRef(key)</c> first.
    /// </exception>
    public ToteSpec GetTote(string inputKey)
    {
        ArgumentNullException.ThrowIfNull(inputKey);
        return Totes.TryGetValue(inputKey, out var tote)
            ? tote
            : throw new InvalidOperationException(
                $"No tote was resolved for input \"{inputKey}\": it is custom, hidden, or not a totes catalog ref.");
    }

    /// <summary>The spec of stock <paramref name="stockId"/>.</summary>
    /// <exception cref="InvalidOperationException">The plan didn't declare that id in its <c>StockIds</c>.</exception>
    public StockSpec GetStock(string stockId)
    {
        ArgumentNullException.ThrowIfNull(stockId);
        return Stock.TryGetValue(stockId, out var stock)
            ? stock
            : throw new InvalidOperationException(
                $"Stock \"{stockId}\" wasn't resolved: add it to the plan's StockIds.");
    }

    private static ReadOnlyDictionary<string, T> Sorted<T>(IEnumerable<KeyValuePair<string, T>> pairs, string name)
    {
        ArgumentNullException.ThrowIfNull(pairs, name);
        var sorted = new SortedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var (key, value) in pairs)
        {
            ArgumentNullException.ThrowIfNull(value, name);
            if (!sorted.TryAdd(key, value))
                throw new ArgumentException($"Key \"{key}\" appears more than once.", name);
        }
        return new ReadOnlyDictionary<string, T>(sorted);
    }
}
