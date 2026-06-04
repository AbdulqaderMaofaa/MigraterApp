using Migrix.Application.DTOs;

namespace Migrix.Application.Interfaces;

public interface IMigrationEngine
{
    Task<MigrationResult> ExecuteMigrationAsync(MigrationRequest request,
        IProgress<ProgressInfo>? progress = null, CancellationToken ct = default);
    Task<MigrationResult> PreviewMigrationAsync(MigrationRequest request,
        CancellationToken ct = default);
}
