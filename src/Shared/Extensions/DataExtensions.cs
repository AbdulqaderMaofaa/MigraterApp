namespace Migrix.Shared.Extensions;

public static class DataExtensions
{
    public static T SafeGet<T>(this Dictionary<string, object?> dict, string key, T defaultValue = default!)
    {
        if (dict.TryGetValue(key, out var value) && value is T typedValue)
            return typedValue;
        return defaultValue;
    }

    public static string SafeString(this Dictionary<string, object?> dict, string key)
    {
        if (dict.TryGetValue(key, out var value) && value != null)
            return value.ToString() ?? string.Empty;
        return string.Empty;
    }

    public static int SafeInt(this Dictionary<string, object?> dict, string key, int defaultValue = 0)
    {
        if (dict.TryGetValue(key, out var value))
        {
            if (value is int i) return i;
            if (value is long l) return (int)l;
            if (int.TryParse(value?.ToString(), out var parsed)) return parsed;
        }
        return defaultValue;
    }

    public static decimal SafeDecimal(this Dictionary<string, object?> dict, string key, decimal defaultValue = 0)
    {
        if (dict.TryGetValue(key, out var value))
        {
            if (value is decimal d) return d;
            if (value is double db) return (decimal)db;
            if (decimal.TryParse(value?.ToString(),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                return parsed;
        }
        return defaultValue;
    }
}
