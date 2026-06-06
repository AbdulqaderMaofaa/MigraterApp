using System.Text.Json;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Shared.Localization;
using Migrix.Domain.Entities;
using Migrix.Domain.Enums;
using Migrix.Shared.Json;

namespace Migrix.Application.Services;

public sealed class MappingConfigurationService : IMappingConfigurationService
{
    private List<MappingProfile> _profiles = [];
    private readonly IMigrationLogger _logger;
    private readonly string _profilesPath;
    public MappingConfigurationService(IMigrationLogger logger, IStorageService? storage = null)
    {
        _logger = logger;
        _profilesPath = storage != null
            ? Path.Combine(storage.BasePath, "Profiles")
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Migrix", "Profiles");
        Directory.CreateDirectory(_profilesPath);
        LoadProfilesFromDisk();
        SeedBundledProfiles();
    }

    public Task<IReadOnlyList<MappingProfile>> GetProfilesAsync()
    {
        return Task.FromResult<IReadOnlyList<MappingProfile>>([.. _profiles]);
    }

    public Task<MappingProfile> GetProfileByIdAsync(Guid id)
    {
        var profile = _profiles.FirstOrDefault(p => p.Id == id);
        if (profile == null)
            throw new KeyNotFoundException(LocalizedStrings.Format("ErrMappingProfileNotFound", id));
        return Task.FromResult(profile);
    }

    public Task<MappingProfile> CreateProfileAsync(MappingConfigurationDto config)
    {
        var profile = new MappingProfile(
            config.ProfileName,
            config.LegacyTableName,
            config.ErpEntityName,
            config.TemplateId)
        {
            Description = config.Description
        };

        foreach (var field in config.FieldMappings.OrderBy(f => f.OrdinalPosition))
        {
            var rule = new MappingRule(
                field.SourceField,
                field.TargetField,
                Enum.TryParse<MappingDataType>(field.DataType, ignoreCase: true, out var dt) ? dt : MappingDataType.String,
                field.OrdinalPosition,
                field.DefaultValue,
                field.IsRequired,
                field.TransformationExpression);
            profile.AddRule(rule);
        }

        _profiles.Add(profile);
        SaveProfileToDisk(profile);
        _logger.LogInfo($"Mapping profile '{config.ProfileName}' created with {config.FieldMappings.Count} rules.");
        return Task.FromResult(profile);
    }

    public Task UpdateProfileAsync(MappingProfile profile)
    {
        var index = _profiles.FindIndex(p => p.Id == profile.Id);
        if (index < 0)
            throw new KeyNotFoundException(LocalizedStrings.Format("ErrMappingProfileNotFound", profile.Id));
        _profiles[index] = profile;
        SaveProfileToDisk(profile);
        return Task.CompletedTask;
    }

    public Task DeleteProfileAsync(Guid id)
    {
        _profiles.RemoveAll(p => p.Id == id);
        var filePath = Path.Combine(_profilesPath, $"profile_{id:N}.json");
        try { if (File.Exists(filePath)) File.Delete(filePath); } catch { }
        _logger.LogInfo($"Mapping profile '{id}' deleted.");
        return Task.CompletedTask;
    }

    public Task<MappingProfile> AutoGenerateProfileAsync(IReadOnlyList<string> sourceFields,
        string legacyTable, string erpEntity, string templateId)
    {
        var profile = new MappingProfile(
            $"Auto-{legacyTable}-to-{erpEntity}",
            legacyTable,
            erpEntity,
            templateId)
        {
            Description = $"Auto-generated mapping from {legacyTable} to {erpEntity}"
        };

        for (int i = 0; i < sourceFields.Count; i++)
        {
            var rule = new MappingRule(
                sourceFields[i],
                sourceFields[i],
                InferDataType(sourceFields[i]),
                i);
            profile.AddRule(rule);
        }

        _profiles.Add(profile);
        SaveProfileToDisk(profile);
        _logger.LogInfo($"Auto-generated mapping profile with {sourceFields.Count} fields.");
        return Task.FromResult(profile);
    }

    private static MappingDataType InferDataType(string fieldName)
    {
        var name = fieldName.ToLowerInvariant();
        if (name.Contains("date") || name.Contains("time")) return MappingDataType.DateTime;
        if (name.Contains("id") && (name.EndsWith("id") || name.EndsWith("_id"))) return MappingDataType.Integer;
        if (name.Contains("count") || name.Contains("qty") || name.Contains("quantity")) return MappingDataType.Integer;
        if (name.Contains("price") || name.Contains("amount") || name.Contains("total") || name.Contains("rate"))
            return MappingDataType.Decimal;
        if (name.Contains("is") || name.Contains("has") || name.Contains("flag") || name.StartsWith("is"))
            return MappingDataType.Boolean;
        return MappingDataType.String;
    }

    private void SaveProfileToDisk(MappingProfile profile)
    {
        try
        {
            var dto = new MappingConfigurationDto
            {
                ProfileName = profile.Name,
                LegacyTableName = profile.LegacyTableName,
                ErpEntityName = profile.ErpEntityName,
                TemplateId = profile.TemplateId,
                Description = profile.Description,
                FieldMappings = [.. profile.MappingRules.Select(r => new FieldMappingDto
                {
                    SourceField = r.SourceField,
                    TargetField = r.TargetField,
                    DataType = r.DataType.ToString(),
                    DefaultValue = r.DefaultValue,
                    IsRequired = r.IsRequired,
                    TransformationExpression = r.TransformationExpression,
                    OrdinalPosition = r.OrdinalPosition
                })]
            };
            var json = JsonSerializer.Serialize(dto, MigrixJsonOptions.Default);
            var filePath = Path.Combine(_profilesPath, $"profile_{profile.Id:N}.json");
            File.WriteAllText(filePath, json);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Failed to save profile '{profile.Id}': {ex.Message}", nameof(MappingConfigurationService));
        }
    }

    private void LoadProfilesFromDisk()
    {
        if (!Directory.Exists(_profilesPath)) return;
        foreach (var file in Directory.GetFiles(_profilesPath, "*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                var dto = JsonSerializer.Deserialize<MappingConfigurationDto>(json, MigrixJsonOptions.Default);
                if (dto == null) continue;

                var profile = new MappingProfile(
                    dto.ProfileName, dto.LegacyTableName, dto.ErpEntityName, dto.TemplateId)
                {
                    Description = dto.Description
                };
                foreach (var field in dto.FieldMappings.OrderBy(f => f.OrdinalPosition))
                {
                    Enum.TryParse<MappingDataType>(field.DataType, ignoreCase: true, out var dt);
                    var rule = new MappingRule(
                        field.SourceField, field.TargetField, dt, field.OrdinalPosition,
                        field.DefaultValue, field.IsRequired, field.TransformationExpression);
                    profile.AddRule(rule);
                }
                _profiles.Add(profile);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to load profile from '{file}': {ex.Message}", nameof(MappingConfigurationService));
            }
        }
        _logger.LogInfo($"Loaded {_profiles.Count} mapping profiles from disk.");
    }

    private void SeedBundledProfiles()
    {
        var seeds = BundledMappingSeedLoader.LoadSeedConfigurations(_logger);
        if (seeds.Count == 0) return;

        var existingNames = _profiles.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var seeded = 0;

        foreach (var config in seeds)
        {
            var existing = _profiles.FirstOrDefault(p =>
                p.Name.Equals(config.ProfileName, StringComparison.OrdinalIgnoreCase));

            if (existing != null &&
                existing.LegacyTableName.Equals(config.LegacyTableName, StringComparison.OrdinalIgnoreCase))
                continue;

            if (existing != null)
            {
                _profiles.Remove(existing);
                var oldPath = Path.Combine(_profilesPath, $"profile_{existing.Id:N}.json");
                try { if (File.Exists(oldPath)) File.Delete(oldPath); } catch { }
                _logger.LogInfo(
                    $"Replacing outdated profile '{config.ProfileName}' ({existing.LegacyTableName} → {config.LegacyTableName}).");
            }

            var profile = BundledMappingSeedLoader.CreateProfile(config);
            _profiles.Add(profile);
            SaveProfileToDisk(profile);
            existingNames.Add(config.ProfileName);
            seeded++;
        }

        if (seeded > 0)
            _logger.LogInfo($"Seeded {seeded} bundled mapping profile(s).");
    }

    public MappingConfigurationDto? GetBundledConfigForLegacyTable(string legacyTableName)
    {
        if (string.IsNullOrWhiteSpace(legacyTableName))
            return null;

        return BundledMappingSeedLoader.LoadSeedConfigurations(_logger)
            .FirstOrDefault(c =>
                c.LegacyTableName.Equals(legacyTableName, StringComparison.OrdinalIgnoreCase));
    }
}
