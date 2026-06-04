using System.Globalization;

namespace Migrix.Shared.Extensions;

public static class StringExtensions
{
    public static bool EqualsIgnoreCase(this string source, string target)
        => string.Equals(source, target, StringComparison.OrdinalIgnoreCase);

    public static bool ContainsIgnoreCase(this string source, string value)
        => source?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false;

    public static string Truncate(this string value, int maxLength)
        => string.IsNullOrEmpty(value) ? value
            : value.Length <= maxLength ? value : value[..maxLength];

    public static string ToPascalCase(this string value)
    {
        if (string.IsNullOrEmpty(value)) return value;

        var words = value.Split(['_', '-', ' '],
            StringSplitOptions.RemoveEmptyEntries);

        for (int i = 0; i < words.Length; i++)
        {
            if (words[i].Length > 0)
            {
                words[i] = char.ToUpper(words[i][0], CultureInfo.InvariantCulture)
                    + words[i][1..].ToLowerInvariant();
            }
        }

        return string.Concat(words);
    }
}
