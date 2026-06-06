using System.Globalization;
using Migrix.Application.Interfaces;
using Migrix.Domain.Entities;
using Migrix.Domain.Enums;

namespace Migrix.Infrastructure.DataAccess;

public sealed class DataTransformer : IDataTransformer
{
    public IReadOnlyList<Dictionary<string, object>> Transform(
        IReadOnlyList<Dictionary<string, object>> sourceData,
        MappingProfile mappingProfile)
    {
        var result = new List<Dictionary<string, object>>(sourceData.Count);

        foreach (var record in sourceData)
        {
            result.Add(TransformRecord(record, mappingProfile));
        }

        return result;
    }

    public Dictionary<string, object> TransformRecord(
        Dictionary<string, object> sourceRecord,
        MappingProfile mappingProfile)
    {
        var target = new Dictionary<string, object>(mappingProfile.MappingRules.Count);

        foreach (var rule in mappingProfile.MappingRules.OrderBy(r => r.OrdinalPosition))
        {
            object? value = null;

            if (sourceRecord.TryGetValue(rule.SourceField, out var sourceValue))
            {
                value = ApplyTransformation(sourceValue, rule);
            }

            if (value == null && rule.DefaultValue != null)
            {
                value = rule.DefaultValue;
            }

            if (value == null && rule.IsRequired)
            {
                value = GetDefaultForType(rule.DataType);
            }

            target[rule.TargetField] = value!;
        }

        return target;
    }

    private static object? ApplyTransformation(object value, MappingRule rule)
    {
        if (value == null)
            return null;

        try
        {
            var stringValue = value.ToString() ?? string.Empty;

            if (!string.IsNullOrEmpty(rule.TransformationExpression))
            {
                stringValue = EvaluateExpression(stringValue, rule.TransformationExpression);
            }

            return rule.DataType switch
            {
                MappingDataType.String => stringValue,
                MappingDataType.Integer => long.TryParse(stringValue, NumberStyles.Any,
                    CultureInfo.InvariantCulture, out var intVal) ? intVal : (object)stringValue,
                MappingDataType.Decimal => decimal.TryParse(stringValue, NumberStyles.Any,
                    CultureInfo.InvariantCulture, out var decVal) ? decVal : (object)stringValue,
                MappingDataType.DateTime => DateTime.TryParse(stringValue,
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var dtVal)
                    ? dtVal : (object)stringValue,
                MappingDataType.Boolean => value switch
                {
                    bool b => b,
                    int or long or short or byte => Convert.ToBoolean(value),
                    _ => bool.TryParse(stringValue, out var boolVal) ? boolVal : (object)stringValue,
                },
                MappingDataType.Guid => Guid.TryParse(stringValue, out var guidVal)
                    ? guidVal : (object)stringValue,
                _ => stringValue
            };
        }
        catch
        {
            return value;
        }
    }

    private static string EvaluateExpression(string value, string expression)
    {
        return expression.ToLowerInvariant() switch
        {
            "trim" => value.Trim(),
            "uppercase" or "upper" => value.ToUpperInvariant(),
            "lowercase" or "lower" => value.ToLowerInvariant(),
            var e when e.StartsWith("prefix:") => e[7..] + value,
            var e when e.StartsWith("suffix:") => value + e[7..],
            var e when e.StartsWith("substring:") => ExtractSubstring(value, e[10..]),
            _ => value
        };
    }

    private static string ExtractSubstring(string value, string parameters)
    {
        var parts = parameters.Split(',');
        if (parts.Length >= 1 && int.TryParse(parts[0].Trim(), out var start))
        {
            if (parts.Length >= 2 && int.TryParse(parts[1].Trim(), out var length))
                return value.Length >= start + length ? value.Substring(start, length) : value;
            return start < value.Length ? value[start..] : value;
        }
        return value;
    }

    private static object? GetDefaultForType(MappingDataType type)
    {
        return type switch
        {
            MappingDataType.String => string.Empty,
            MappingDataType.Integer => 0L,
            MappingDataType.Decimal => 0m,
            MappingDataType.Boolean => false,
            _ => null
        };
    }
}
