namespace Migrix.Application.Interfaces;

public interface IApiUploadService
{
    Task<bool> UploadFileAsync(byte[] fileData, string fileName, string templateId,
        IProgress<double>? uploadProgress = null, CancellationToken ct = default);

    Task<bool> UploadFileAsync(Stream fileStream, string fileName, string templateId,
        IProgress<double>? uploadProgress = null, CancellationToken ct = default);

    Task<bool> UploadDataDirectAsync(IReadOnlyList<Dictionary<string, object>> data,
        string entityName, CancellationToken ct = default);
    Task<ApiHealthStatus> CheckApiHealthAsync(CancellationToken ct = default);
}

public sealed record ApiHealthStatus
{
    public bool IsAvailable { get; init; }
    public string ApiVersion { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}
