using System.Text.Json;
using System.Text.RegularExpressions;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Shared.Json;

namespace Migrix.Application.Services;

public sealed class MigrationSourceRegistry(IMigrationLogger logger) : IMigrationSourceRegistry
{
    private static readonly Regex OrderPrefix = new(@"^(\d{2})-", RegexOptions.Compiled);

    private static readonly HashSet<int> OptionalOrders = [2, 3, 4];

    private static readonly Dictionary<string, string> SourceOrderBy = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Products"] = "code, unitNameAr, salesPrice",
        ["GlAccounts"] = "level, accountNumber",
        ["OpeningInventory"] = "productCode, storeName"
    };

    private IReadOnlyList<MigrationSourceDto>? _cachedSources;
    private IReadOnlyList<MigrationSourceDto> Sources => _cachedSources ??= LoadSources();

    public IReadOnlyList<MigrationSourceDto> GetAllSources() => Sources;

    public MigrationSourceDto? GetByViewName(string viewName) =>
        Sources.FirstOrDefault(s =>
            s.ViewName.Equals(viewName, StringComparison.OrdinalIgnoreCase));

    public MigrationSourceDto? GetByProfileName(string profileName) =>
        Sources.FirstOrDefault(s =>
            s.ProfileName.Equals(profileName, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<MigrationSourceDto> GetSourcesForBulkExport(bool includeOptional) =>
        Sources
            .Where(s => includeOptional || !s.IsOptional)
            .OrderBy(s => s.ExportOrder)
            .ThenBy(s => s.ViewName, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private IReadOnlyList<MigrationSourceDto> LoadSources()
    {
        var seedDirectory = BundledMappingSeedLoader.ResolveSeedDirectory();
        if (seedDirectory == null)
        {
            logger.LogDebug("Migration source registry: seed directory not found.");
            return [];
        }

        var list = new List<MigrationSourceDto>();

        foreach (var file in Directory.GetFiles(seedDirectory, "*.json").OrderBy(f => f))
        {
            var fileName = Path.GetFileNameWithoutExtension(file);
            if (fileName.StartsWith("profile_", StringComparison.OrdinalIgnoreCase))
                continue;

            try
            {
                var json = File.ReadAllText(file);
                var config = JsonSerializer.Deserialize<MappingConfigurationDto>(json, MigrixJsonOptions.Default);
                if (config == null || string.IsNullOrWhiteSpace(config.ProfileName))
                    continue;

                var exportOrder = 100;
                var match = OrderPrefix.Match(fileName);
                if (match.Success && int.TryParse(match.Groups[1].Value, out var order))
                    exportOrder = order;

                var orderedFields = config.FieldMappings.OrderBy(f => f.OrdinalPosition).ToList();

                list.Add(new MigrationSourceDto
                {
                    SourceId = config.LegacyTableName,
                    ProfileName = config.ProfileName,
                    ViewName = config.LegacyTableName,
                    SourceTable = config.SourceTable,
                    SourceQuery = config.SourceQuery,
                    TemplateId = string.IsNullOrWhiteSpace(config.TemplateId) ? null : config.TemplateId,
                    ErpEntityName = config.ErpEntityName,
                    ExportOrder = exportOrder,
                    IsOptional = OptionalOrders.Contains(exportOrder),
                    OrderByClause = SourceOrderBy.GetValueOrDefault(config.LegacyTableName),
                    SourceFields = orderedFields.Select(f => f.SourceField).ToList(),
                    TargetColumns = orderedFields.Select(f => f.TargetField).ToList()
                });
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to load migration source '{file}': {ex.Message}",
                    nameof(MigrationSourceRegistry));
            }
        }

        logger.LogInfo($"Migration source registry loaded {list.Count} source(s).");
        return list;
    }
}
