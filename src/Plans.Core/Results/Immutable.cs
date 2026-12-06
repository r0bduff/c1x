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
        return new ReadOnlyDictionary<TKey, TValue>(new Dictionary<TKey, TValue>(items));
    }
}
