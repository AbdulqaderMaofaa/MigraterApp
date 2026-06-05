using Migrix.Application.DTOs;

namespace Migrix.Application.Interfaces;

public interface IMigrationSourceRegistry
{
    IReadOnlyList<MigrationSourceDto> GetAllSources();
    MigrationSourceDto? GetByViewName(string viewName);
    MigrationSourceDto? GetByProfileName(string profileName);
    IReadOnlyList<MigrationSourceDto> GetSourcesForBulkExport(bool includeOptional);
}
