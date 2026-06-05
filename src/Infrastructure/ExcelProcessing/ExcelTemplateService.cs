using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Infrastructure.ApiIntegration;

namespace Migrix.Infrastructure.ExcelProcessing;

public sealed class ExcelTemplateService(IErpApiClient apiClient, IMigrationLogger logger,
    IStorageService storage, ExcelTemplateValidator validator) : IExcelTemplateService
{
    private static readonly Dictionary<string, TemplateInfoDto> BuiltInTemplates = new()
    {
        ["GlAccountChart"] = Template("GlAccountChart", "دليل الحسابات", "قالب استيراد دليل الحسابات"),
        ["TaxCategories"] = Template("TaxCategories", "تصنيفات الضريبة", "قالب استيراد تصنيفات ضريبة القيمة المضافة"),
        ["Units"] = Template("Units", "وحدات القياس", "قالب استيراد وحدات القياس"),
        ["ProductCategories"] = Template("ProductCategories", "مجموعات المنتجات", "قالب استيراد مجموعات المنتجات"),
        ["Warehouses"] = Template("Warehouses", "المستودعات", "قالب استيراد المستودعات"),
        ["Customers"] = Template("Customers", "العملاء", "قالب استيراد العملاء"),
        ["Vendors"] = Template("Vendors", "الموردين", "قالب استيراد الموردين"),
        ["Products"] = Template("Products", "المنتجات", "قالب استيراد المنتجات (وحدات + أسعار + ضريبة + مخزون)"),
        ["OpeningBalance"] = Template("OpeningBalance", "الأرصدة الافتتاحية", "قالب استيراد الأرصدة الافتتاحية"),
        ["OpeningInventory"] = Template("OpeningInventory", "مخزون افتتاحي", "قالب استيراد المخزون الافتتاحي"),
        ["Currencies"] = Template("Currencies", "العملات", "قالب استيراد العملات"),
    };

    private static TemplateInfoDto Template(string id, string name, string description) => new()
    {
        Id = id,
        Name = name,
        Version = "1.0",
        Description = description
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
