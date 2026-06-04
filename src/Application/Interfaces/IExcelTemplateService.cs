using Migrix.Application.DTOs;

namespace Migrix.Application.Interfaces;

public interface IExcelTemplateService
{
    Task<IReadOnlyList<TemplateInfoDto>> GetAvailableTemplatesAsync(CancellationToken ct = default);
    Task<byte[]> DownloadTemplateAsync(string templateId, CancellationToken ct = default);
    Task<bool> ValidateTemplateAsync(byte[] templateData, string templateId,
        CancellationToken ct = default);
    string SaveTemplateLocally(byte[] templateData, string templateId);
}
