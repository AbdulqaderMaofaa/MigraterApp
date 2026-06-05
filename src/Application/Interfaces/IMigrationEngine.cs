using Migrix.Application.DTOs;
using Migrix.Domain.ValueObjects;

namespace Migrix.Application.Interfaces;

public interface IMigrationEngine
{
    Task<MigrationResult> ExecuteMigrationAsync(MigrationRequest request,
        IProgress<ProgressInfo>? progress = null, CancellationToken ct = default);
    Task<BulkMigrationResult> ExecuteBulkExportAsync(
        ConnectionConfig connection,
        string outputDirectory,
        bool includeOptionalSources,
        IReadOnlyList<string>? sourceIds,
        IProgress<BulkProgressInfo>? progress,
        CancellationToken ct);
    Task<MigrationResult> PreviewMigrationAsync(MigrationRequest request,
        CancellationToken ct = default);
}
