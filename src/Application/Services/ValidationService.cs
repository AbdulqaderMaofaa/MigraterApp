using System.Globalization;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Shared.Localization;

namespace Migrix.Application.Services;

public sealed class ValidationService : IValidationService
{
    public IReadOnlyList<ValidationError> ValidateRecord(Dictionary<string, object> record,
        IReadOnlyList<FieldMappingDto> mappings)
    {
        var errors = new List<ValidationError>();

        foreach (var mapping in mappings)
        {
            var value = record.TryGetValue(mapping.SourceField, out var v) ? v : null;

            if (mapping.IsRequired && (value == null || (value is string s && string.IsNullOrWhiteSpace(s))))
            {
                errors.Add(new ValidationError
                {
                    Field = mapping.SourceField,
                    Message = LocalizedStrings.Format("ErrRequiredFieldMissing", mapping.SourceField),
                    Severity = ValidationSeverity.Error
                });
                continue;
            }

            if (value != null)
            {
                var typeError = ValidateType(value, mapping);
                if (typeError != null)
                    errors.Add(typeError);
            }
        }

        return errors;
    }

    public IReadOnlyList<ValidationResult> ValidateDataset(
        IReadOnlyList<Dictionary<string, object>> data,
        IReadOnlyList<FieldMappingDto> mappings)
    {
        if (data.Count == 0)
            return [new ValidationResult { TotalRecords = 0 }];

        var allErrors = new List<ValidationError>();

        for (int i = 0; i < data.Count; i++)
        {
            var recordErrors = ValidateRecord(data[i], mappings);
            foreach (var error in recordErrors)
            {
                allErrors.Add(error with { RecordIndex = i });
            }
        }

        return
        [
            new ValidationResult
            {
                TotalRecords = data.Count,
                Errors = allErrors
            }
        ];
    }

    public IReadOnlyList<ValidationResult> ValidateExportRows(
        IReadOnlyList<Dictionary<string, object>> data,
        IReadOnlyList<FieldMappingDto> mappings)
    {
        if (data.Count == 0)
            return [new ValidationResult { TotalRecords = 0 }];

        var allErrors = new List<ValidationError>();

        for (int i = 0; i < data.Count; i++)
        {
            foreach (var mapping in mappings.Where(m => m.IsRequired))
            {
                var value = data[i].TryGetValue(mapping.TargetField, out var v) ? v : null;
                if (value == null || (value is string s && string.IsNullOrWhiteSpace(s)))
                {
                    allErrors.Add(new ValidationError
                    {
                        RecordIndex = i,
                        Field = mapping.TargetField,
                        Message = LocalizedStrings.Format("ErrRequiredFieldMissing", mapping.TargetField),
                        Severity = ValidationSeverity.Error
                    });
                }
            }
        }

        return
        [
            new ValidationResult
            {
                TotalRecords = data.Count,
                Errors = allErrors
            }
        ];
    }

    private static ValidationError? ValidateType(object value, FieldMappingDto mapping)
    {
        try
        {
            switch (mapping.DataType.ToLowerInvariant())
            {
                case "integer" or "number":
                    if (value is int or long or short or byte or sbyte or uint or ulong or ushort)
                        break;
                    Convert.ToInt64(value, CultureInfo.InvariantCulture);
                    break;
                case "decimal":
                    if (value is decimal or double or float or int or long)
                        break;
                    Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                    break;
                case "datetime":
                    if (value is not DateTime)
                        Convert.ToDateTime(value, CultureInfo.InvariantCulture);
                    break;
                case "boolean":
                    if (value is bool)
                        break;
                    if (value is int or long or short or byte)
                    {
                        Convert.ToBoolean(value);
                        break;
                    }
                    Convert.ToBoolean(value);
                    break;
            }
            return null;
        }
        catch
        {
            return new ValidationError
            {
                Field = mapping.SourceField,
                Message = LocalizedStrings.Format("ErrInvalidFieldType", value, mapping.DataType),
                Severity = ValidationSeverity.Error
            };
        }
    }
}
