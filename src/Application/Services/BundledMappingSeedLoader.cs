using System.Text.Json;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Entities;
using Migrix.Domain.Enums;
using Migrix.Shared.Json;

namespace Migrix.Application.Services;

internal static class BundledMappingSeedLoader
{
    private const string SeedFolderName = "SeedData/Mappings";

    public static IReadOnlyList<MappingConfigurationDto> LoadSeedConfigurations(IMigrationLogger logger)
    {
        var seedDirectory = ResolveSeedDirectory();
        if (seedDirectory == null)
        {
            logger.LogDebug("Bundled mapping seed directory not found.");
            return [];
        }

        var configs = new List<MappingConfigurationDto>();
        foreach (var file in Directory.GetFiles(seedDirectory, "*.json").OrderBy(f => f))
        {
            if (Path.GetFileName(file).StartsWith("profile_", StringComparison.OrdinalIgnoreCase))
                continue;

            try
            {
                var json = File.ReadAllText(file);
                var dto = JsonSerializer.Deserialize<MappingConfigurationDto>(json, MigrixJsonOptions.Default);
                if (dto != null && !string.IsNullOrWhiteSpace(dto.ProfileName))
                    configs.Add(dto);
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to load seed mapping '{file}': {ex.Message}",
                    nameof(BundledMappingSeedLoader));
            }
        }

        logger.LogInfo($"Found {configs.Count} bundled mapping seed(s) in '{seedDirectory}'.");
        return configs;
    }

    public static MappingProfile CreateProfile(MappingConfigurationDto config)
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
            Enum.TryParse<MappingDataType>(field.DataType, ignoreCase: true, out var dt);
            profile.AddRule(new MappingRule(
                field.SourceField,
                field.TargetField,
                dt,
                field.OrdinalPosition,
                field.DefaultValue,
                field.IsRequired,
                field.TransformationExpression));
        }

        return profile;
    }

    public static string? ResolveSeedDirectory()
    {
        var candidates = new List<string>
        {
            Path.Combine(AppContext.BaseDirectory, SeedFolderName)
        };

        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 8 && !string.IsNullOrEmpty(dir); i++)
        {
            candidates.Add(Path.Combine(dir, "docs", "mappings"));
            candidates.Add(Path.GetFullPath(Path.Combine(dir, "..", "docs", "mappings")));
            dir = Path.GetDirectoryName(dir);
        }

        return candidates.FirstOrDefault(Directory.Exists);
    }
}
