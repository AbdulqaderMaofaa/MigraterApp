namespace Migrix.Domain.Enums;

public enum MigrationStatus
{
    Pending = 0,
    Extracting = 1,
    Transforming = 2,
    Populating = 3,
    Exporting = 4,
    Completed = 5,
    Failed = 6,
    PartiallyCompleted = 7,
    Cancelled = 8
}
