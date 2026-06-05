using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Infrastructure.ApiIntegration;

namespace Migrix.Infrastructure.ExcelProcessing;

public sealed class ExcelTemplateService(IErpApiClient apiClient, IMigrationLogger logger,
    IStorageService storage, ExcelTemplateValidator validator) : IExcelTemplateService
{
    private static readonly Dictionary<string, TemplateInfoDto> BuiltInTemplates = new()
    {
        ["Products"] = new TemplateInfoDto
        {
            Id = "Products",
            Name = "المنتجات",
            Version = "1.0",
            Description = "قالب استيراد المنتجات"
        },
        ["Customers"] = new TemplateInfoDto
        {
            Id = "Customers",
            Name = "العملاء",
            Version = "1.0",
            Description = "قالب استيراد العملاء"
        },
        ["Suppliers"] = new TemplateInfoDto
        {
            Id = "Suppliers",
            Name = "الموردين",
            Version = "1.0",
            Description = "قالب استيراد الموردين"
        },
        ["Invoices"] = new TemplateInfoDto
        {
            Id = "Invoices",
            Name = "الفواتير",
            Version = "1.0",
            Description = "قالب استيراد الفواتير"
        },
        ["Categories"] = new TemplateInfoDto
        {
            Id = "Categories",
            Name = "التصنيفات",
            Version = "1.0",
            Description = "قالب استيراد التصنيفات"
        },
    };

    public async Task<IReadOnlyList<TemplateInfoDto>> GetAvailableTemplatesAsync(
        CancellationToken ct = default)
    {
        await Task.CompletedTask;
        return [.. BuiltInTemplates.Values];
    }

    public async Task<byte[]> DownloadTemplateAsync(string templateId,
        CancellationToken ct = default)
    {
        var localFile = GetCachedPath(templateId);
        if (File.Exists(localFile))
        {
            logger.LogDebug($"Loading template from cache: {localFile}");
            return await File.ReadAllBytesAsync(localFile, ct);
        }

        try
        {
            var request = new YusrGenerateTemplateRequest { DataType = templateId };
            var data = await apiClient.PostAndDownloadAsync(
                "/api/v1/DataImportExport/GenerateImportTemplate", request, ct);

            await File.WriteAllBytesAsync(localFile, data, ct);
            logger.LogInfo($"Template '{templateId}' generated and cached " +
                $"({data.Length / 1024} KB).");
            return data;
        }
        catch (Exception ex)
        {
            logger.LogError($"Failed to generate template '{templateId}': {ex.Message}",
                nameof(ExcelTemplateService), ex.ToString());

            if (File.Exists(localFile))
                return await File.ReadAllBytesAsync(localFile, ct);

            throw;
        }
    }

    public Task<bool> ValidateTemplateAsync(byte[] templateData, string templateId,
        CancellationToken ct = default)
    {
        _ = ct;
        var templateInfo = BuiltInTemplates.GetValueOrDefault(templateId)
            ?? new TemplateInfoDto { Id = templateId, Name = templateId };
        var errors = validator.Validate(templateData, templateInfo);
        var valid = errors.Count == 0;

        logger.LogDebug($"Template '{templateId}' validation: {(valid ? "Passed" : "Failed")}");

        return Task.FromResult(valid);
    }

    public string SaveTemplateLocally(byte[] templateData, string templateId)
    {
        var path = GetCachedPath(templateId);
        File.WriteAllBytes(path, templateData);
        return path;
    }

    private string GetCachedPath(string templateId) =>
        Path.Combine(storage.TemplatesPath, $"{templateId}.xlsx");
}
