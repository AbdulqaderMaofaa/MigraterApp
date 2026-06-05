using System.Globalization;

namespace Migrix.Shared.Localization;

public static class LocalizedStrings
{
    private static IReadOnlyDictionary<string, string> _current = ArabicResources.Messages;

    public static bool IsArabic { get; private set; } = true;

    public static void SetCulture(string cultureName)
    {
        IsArabic = cultureName.StartsWith("ar", StringComparison.OrdinalIgnoreCase);
        _current = IsArabic ? ArabicResources.Messages : EnglishResources.Messages;
        var culture = new CultureInfo(cultureName);
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
    }

    public static string Get(string key) =>
        _current.TryGetValue(key, out var value) ? value : key;

    public static string Format(string key, params object[] args) =>
        string.Format(Get(key), args);
}
