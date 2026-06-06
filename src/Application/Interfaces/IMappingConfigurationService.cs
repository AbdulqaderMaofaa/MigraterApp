using Migrix.Application.DTOs;
using Migrix.Domain.Entities;

namespace Migrix.Application.Interfaces;

public interface IMappingConfigurationService
{
    Task<IReadOnlyList<MappingProfile>> GetProfilesAsync();
    Task<MappingProfile> GetProfileByIdAsync(Guid id);
    Task<MappingProfile> CreateProfileAsync(MappingConfigurationDto config);
    Task UpdateProfileAsync(MappingProfile profile);
    Task DeleteProfileAsync(Guid id);
    Task<MappingProfile> AutoGenerateProfileAsync(IReadOnlyList<string> sourceFields,
        string legacyTable, string erpEntity, string templateId);
    MappingConfigurationDto? GetBundledConfigForLegacyTable(string legacyTableName);
}
