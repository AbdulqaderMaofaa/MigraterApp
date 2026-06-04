using System.Text.Json;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Entities;
using Migrix.Domain.ValueObjects;

namespace Migrix.Infrastructure.Learning;

public sealed class AssistantService : IAssistantService
{
    private readonly IMappingConfigurationService _mappingService;
    private readonly string _basePath;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private const int MaxRecentItems = 10;

    public AssistantService(IMappingConfigurationService mappingService,
        IStorageService? storage = null)
    {
        _mappingService = mappingService;
        _basePath = storage != null
            ? Path.Combine(storage.BasePath, "Assistant")
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Migrix", "Assistant");
        Directory.CreateDirectory(_basePath);
    }

    public Task<IReadOnlyList<ConnectionConfig>> GetRecentConnectionsAsync()
    {
        var list = LoadList<ConnectionConfig>("recent-connections.json");
        return Task.FromResult<IReadOnlyList<ConnectionConfig>>(list);
    }

    public Task SaveRecentConnectionAsync(ConnectionConfig config)
    {
        var list = LoadList<ConnectionConfig>("recent-connections.json");
        list.RemoveAll(c => c.Server == config.Server && c.Database == config.Database);
        list.Insert(0, config);
        if (list.Count > MaxRecentItems) list = [.. list.Take(MaxRecentItems)];
        SaveList("recent-connections.json", list);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<string>> GetRecentTemplatesAsync()
    {
        var list = LoadList<string>("recent-templates.json");
        return Task.FromResult<IReadOnlyList<string>>(list);
    }

    public Task SaveRecentTemplateAsync(string templateId)
    {
        var list = LoadList<string>("recent-templates.json");
        list.RemoveAll(t => t == templateId);
        list.Insert(0, templateId);
        if (list.Count > MaxRecentItems) list = [.. list.Take(MaxRecentItems)];
        SaveList("recent-templates.json", list);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<string>> GetRecentTablesAsync()
    {
        var list = LoadList<string>("recent-tables.json");
        return Task.FromResult<IReadOnlyList<string>>(list);
    }

    public Task SaveRecentTableAsync(string tableName)
    {
        var list = LoadList<string>("recent-tables.json");
        list.RemoveAll(t => t.Equals(tableName, StringComparison.OrdinalIgnoreCase));
        list.Insert(0, tableName);
        if (list.Count > MaxRecentItems) list = [.. list.Take(MaxRecentItems)];
        SaveList("recent-tables.json", list);
        return Task.CompletedTask;
    }

    public async Task RecordImportAsync(ImportHistoryRecord record)
    {
        var historyPath = Path.Combine(_basePath, "History");
        Directory.CreateDirectory(historyPath);
        var filePath = Path.Combine(historyPath, $"import_{record.Id:N}.json");
        var json = JsonSerializer.Serialize(record, JsonOptions);
        await File.WriteAllTextAsync(filePath, json);

        await SaveRecentTableAsync(record.Source.TableName);
        await SaveRecentTemplateAsync(record.TemplateId);
    }

    public Task<IReadOnlyList<ImportHistoryDto>> GetImportHistoryAsync()
    {
        var historyPath = Path.Combine(_basePath, "History");
        var list = new List<ImportHistoryDto>();

        if (!Directory.Exists(historyPath))
            return Task.FromResult<IReadOnlyList<ImportHistoryDto>>(list);

        foreach (var file in Directory.GetFiles(historyPath, "*.json").OrderByDescending(f => File.GetLastWriteTime(f)))
        {
            try
            {
                var json = File.ReadAllText(file);
                var record = JsonSerializer.Deserialize<ImportHistoryRecord>(json, JsonOptions);
                if (record != null)
                {
                    list.Add(new ImportHistoryDto
                    {
                        Id = record.Id,
                        JobName = record.JobName,
                        Server = record.Source.Server,
                        Database = record.Source.Database,
                        TableName = record.Source.TableName,
                        ErpEntity = record.Source.ErpEntity,
                        TemplateId = record.TemplateId,
                        TemplateName = record.TemplateName,
                        TemplateVersion = record.TemplateVersion,
                        ErpModule = record.ErpModule,
                        TotalRecords = record.TotalRecords,
                        ProcessedRecords = record.ProcessedRecords,
                        FailedRecords = record.FailedRecords,
                        Success = record.Success,
                        StartedAt = record.StartedAt,
                        CompletedAt = record.CompletedAt,
                        OutputFilePath = record.OutputFilePath,
                        FileUploaded = record.FileUploaded,
                        ProfileName = record.ProfileName
                    });
                }
            }
            catch { }
        }

        return Task.FromResult<IReadOnlyList<ImportHistoryDto>>(list);
    }

    public Task DeleteImportAsync(Guid id)
    {
        var historyPath = Path.Combine(_basePath, "History");
        if (!Directory.Exists(historyPath))
            return Task.CompletedTask;

        var filePath = Path.Combine(historyPath, $"import_{id:N}.json");
        try
        {
            if (File.Exists(filePath))
                File.Delete(filePath);
        }
        catch { }
        return Task.CompletedTask;
    }

    public Task ClearImportHistoryAsync()
    {
        var historyPath = Path.Combine(_basePath, "History");
        if (Directory.Exists(historyPath))
        {
            foreach (var file in Directory.GetFiles(historyPath, "*.json"))
                try { File.Delete(file); } catch { }
        }
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<MappingConfigurationDto>> FindMatchingProfilesAsync(string tableName)
    {
        var allProfiles = await _mappingService.GetProfilesAsync();
        return [.. allProfiles
            .Where(p => p.LegacyTableName.Equals(tableName, StringComparison.OrdinalIgnoreCase))
            .Select(p => new MappingConfigurationDto
            {
                ProfileName = p.Name,
                LegacyTableName = p.LegacyTableName,
                ErpEntityName = p.ErpEntityName,
                TemplateId = p.TemplateId,
                Description = p.Description,
                FieldMappings = [.. p.MappingRules.Select(r => new FieldMappingDto
                {
                    SourceField = r.SourceField,
                    TargetField = r.TargetField,
                    DataType = r.DataType.ToString(),
                    DefaultValue = r.DefaultValue,
                    IsRequired = r.IsRequired,
                    TransformationExpression = r.TransformationExpression,
                    OrdinalPosition = r.OrdinalPosition
                })]
            })];
    }

    private List<T> LoadList<T>(string fileName)
    {
        var path = Path.Combine(_basePath, fileName);
        if (!File.Exists(path)) return [];
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<T>>(json, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private void SaveList<T>(string fileName, List<T> list)
    {
        var path = Path.Combine(_basePath, fileName);
        var json = JsonSerializer.Serialize(list, JsonOptions);
        File.WriteAllText(path, json);
    }
}
