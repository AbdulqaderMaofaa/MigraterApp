using Migrix.Application.DTOs;

namespace Migrix.Application.Interfaces;

public interface IValidationService
{
    IReadOnlyList<ValidationError> ValidateRecord(Dictionary<string, object> record,
        IReadOnlyList<FieldMappingDto> mappings);
    IReadOnlyList<ValidationResult> ValidateDataset(
        IReadOnlyList<Dictionary<string, object>> data,
        IReadOnlyList<FieldMappingDto> mappings);
    IReadOnlyList<ValidationResult> ValidateExportRows(
        IReadOnlyList<Dictionary<string, object>> data,
        IReadOnlyList<FieldMappingDto> mappings);
}

public sealed record ValidationError
{
    public int? RecordIndex { get; init; }
    public string Field { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public ValidationSeverity Severity { get; init; }
}

public enum ValidationSeverity
{
    Warning = 0,
    Error = 1
}

public sealed record ValidationResult
{
    public bool IsValid => Errors.Count == 0;
    public int TotalRecords { get; init; }
    public int ErrorCount => Errors.Count(e => e.Severity == ValidationSeverity.Error);
    public int WarningCount => Errors.Count(e => e.Severity == ValidationSeverity.Warning);
    public IReadOnlyList<ValidationError> Errors { get; init; } = Array.Empty<ValidationError>();
}
