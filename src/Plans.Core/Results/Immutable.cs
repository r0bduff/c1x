using System.Collections.ObjectModel;

namespace Plans.Core.Results;

/// <summary>Copies a caller's collection so a record can't be changed through the original.</summary>
internal static class Immutable
{
    public static IReadOnlyList<T> Copy<T>(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return Array.AsReadOnly(items.ToArray());
    }

    public static IReadOnlyDictionary<TKey, TValue> Copy<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> items)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(items);
        // Keep the caller's key comparer (e.g. case-insensitive keys) if it has one.
        var copy = items is Dictionary<TKey, TValue> source
            ? new Dictionary<TKey, TValue>(source, source.Comparer)
            : new Dictionary<TKey, TValue>(items);
        return new ReadOnlyDictionary<TKey, TValue>(copy);
    }
}
