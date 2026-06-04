using Migrix.Application.DTOs;
using Migrix.Domain.Entities;
using Migrix.Domain.ValueObjects;

namespace Migrix.Application.Interfaces;

public interface IAssistantService
{
    Task<IReadOnlyList<ConnectionConfig>> GetRecentConnectionsAsync();
    Task SaveRecentConnectionAsync(ConnectionConfig config);

    Task<IReadOnlyList<string>> GetRecentTemplatesAsync();
    Task SaveRecentTemplateAsync(string templateId);

    Task<IReadOnlyList<string>> GetRecentTablesAsync();
    Task SaveRecentTableAsync(string tableName);

    Task RecordImportAsync(ImportHistoryRecord record);
    Task<IReadOnlyList<ImportHistoryDto>> GetImportHistoryAsync();
    Task DeleteImportAsync(Guid id);
    Task ClearImportHistoryAsync();

    Task<IReadOnlyList<MappingConfigurationDto>> FindMatchingProfilesAsync(string tableName);
}
