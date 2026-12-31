namespace MacStatDisplay.Helpers;

internal static class DictionaryExtensions
{
    public static TValue GetOrAdd<TKey, TValue>(this Dictionary<TKey, TValue> dictionary, TKey key, Func<TValue> factory)
        where TKey : notnull
    {
        if (!dictionary.TryGetValue(key, out var value))
        {
            value = factory();
            dictionary[key] = value;
        }

        return value;
    }

    public static void RemoveWhere<TKey, TValue>(this Dictionary<TKey, TValue> dictionary, Func<TKey, bool> predicate)
        where TKey : notnull
    {
        foreach (var key in dictionary.Keys)
        {
            if (predicate(key))
            {
                dictionary.Remove(key);
            }
        }
    }
}
