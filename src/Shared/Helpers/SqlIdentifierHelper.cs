using System.Text.RegularExpressions;
using Migrix.Domain.Enums;
using Migrix.Shared.Localization;

namespace Migrix.Shared.Helpers;

public static partial class SqlIdentifierHelper
{
    private static readonly Regex SafeIdentifier = SafeIdentifierRegex();

    public static string GetQualifiedTableName(string tableName, DatabaseProvider provider)
    {
        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException(LocalizedStrings.Get("ErrTableNameRequired"), nameof(tableName));

        if (tableName.Contains('.'))
        {
            var parts = tableName.Split('.', 2);
            return provider == DatabaseProvider.PostgreSql
                ? $"{QuoteIdentifier(parts[0], provider)}.{QuoteIdentifier(parts[1], provider)}"
                : $"{QuoteIdentifier(parts[0], provider)}.{QuoteIdentifier(parts[1], provider)}";
        }

        var schema = provider == DatabaseProvider.PostgreSql ? "public" : "dbo";
        return $"{QuoteIdentifier(schema, provider)}.{QuoteIdentifier(tableName, provider)}";
    }

    public static string QuoteIdentifier(string identifier, DatabaseProvider provider)
    {
        if (!SafeIdentifier.IsMatch(identifier))
            throw new ArgumentException(LocalizedStrings.Format("ErrInvalidSqlIdentifier", identifier), nameof(identifier));

        return provider == DatabaseProvider.PostgreSql
            ? $"\"{identifier}\""
            : $"[{identifier}]";
    }

    [GeneratedRegex("^[a-zA-Z_][a-zA-Z0-9_]*$")]
    private static partial Regex SafeIdentifierRegex();
}
