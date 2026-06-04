using Migrix.Application.Interfaces;

namespace Migrix.Infrastructure.ApiIntegration;

public sealed class ApiUploadService(IErpApiClient apiClient, IMigrationLogger logger) : IApiUploadService
{
    public async Task<bool> UploadFileAsync(byte[] fileData, string fileName, string templateId,
        IProgress<double>? uploadProgress = null, CancellationToken ct = default)
    {
        // Delegate to stream-based API to avoid duplicating logic
        await using var ms = new MemoryStream(fileData);
        return await UploadFileAsync(ms, fileName, templateId, uploadProgress, ct).ConfigureAwait(false);
    }

    public async Task<bool> UploadFileAsync(Stream fileStream, string fileName, string templateId,
        IProgress<double>? uploadProgress = null, CancellationToken ct = default)
    {
        try
        {
            uploadProgress?.Report(0);

            var result = await apiClient.PostFileAsync(
                "/api/v1/DataImportExport/Import", fileStream, fileName, uploadProgress, ct).ConfigureAwait(false);

            uploadProgress?.Report(100);
            logger.LogInfo(result
                ? $"File '{fileName}' uploaded successfully."
                : $"File '{fileName}' upload failed.");
            return result;
        }
        catch (Exception ex)
        {
            logger.LogError($"Upload error: {ex.Message}", nameof(ApiUploadService), ex.ToString());
            return false;
        }
    }

    public async Task<bool> UploadDataDirectAsync(IReadOnlyList<Dictionary<string, object>> data,
        string entityName, CancellationToken ct = default)
    {
        try
        {
            var endpoint = "/api/v1/DataImportExport/ImportJson";
            var result = await apiClient.PostAsync<ImportResponse>(
                endpoint, new { dataType = entityName, records = data }, ct);

            logger.LogInfo(result != null
                ? $"Direct data upload for '{entityName}' successful."
                : $"Direct data upload for '{entityName}' failed.");
            return result?.Succeeded ?? false;
        }
        catch (Exception ex)
        {
            logger.LogError($"Direct upload error: {ex.Message}",
                nameof(ApiUploadService), ex.ToString());
            return false;
        }
    }

    public async Task<ApiHealthStatus> CheckApiHealthAsync(CancellationToken ct = default)
    {
        try
        {
            var result = await apiClient.GetAsync<HealthCheckResponse>(
                "/api/v1/Health/Check", ct);
            return new ApiHealthStatus
            {
                IsAvailable = result?.Succeeded ?? false,
                ApiVersion = result?.Version ?? "Unknown",
                Message = result?.Succeeded == true
                    ? "Yusr API is reachable."
                    : "Yusr API is not reachable."
            };
        }
        catch
        {
            return new ApiHealthStatus
            {
                IsAvailable = false,
                ApiVersion = "Unknown",
                Message = "Yusr API is not reachable."
            };
        }
    }

    private sealed record ImportResponse
    {
        public bool Succeeded { get; init; }
        public string Message { get; init; } = string.Empty;
    }

    private sealed record HealthCheckResponse
    {
        public bool Succeeded { get; init; }
        public string Version { get; init; } = string.Empty;
    }
}
