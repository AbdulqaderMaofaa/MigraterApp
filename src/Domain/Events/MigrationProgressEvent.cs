using Migrix.Domain.Enums;

namespace Migrix.Domain.Events;

public sealed record MigrationProgressEvent(
    Guid JobId,
    MigrationStatus Status,
    int Current,
    int Total,
    string Stage,
    string? Message = null);
