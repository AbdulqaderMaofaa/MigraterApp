using System.Net.Http.Headers;
using System.Text.Json;
using Migrix.Application.Interfaces;
using Migrix.Shared.Json;
using Migrix.Shared.Localization;

namespace Migrix.Infrastructure.ApiIntegration;

public sealed class ErpApiClient : IErpApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IErpAuthService _auth;
    private readonly IErpApiConfiguration _apiConfig;

    public ErpApiClient(IHttpClientFactory httpClientFactory, IErpAuthService auth,
        IErpApiConfiguration apiConfig)
    {
        _httpClient = httpClientFactory.CreateClient("ErpApi");
        _auth = auth;
        _apiConfig = apiConfig;
    }

    private void ApplyAuth()
    {
        _httpClient.DefaultRequestHeaders.Authorization = null;
        if (_auth.IsAuthenticated && _auth.AccessToken != null)
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.AccessToken);
    }

    private void EnsureAuthenticated()
    {
        if (!_auth.IsAuthenticated)
            throw new UnauthorizedAccessException(LocalizedStrings.Get("ErrYusrSignInRequired"));
    }

    public async Task<T> PostAsync<T>(string endpoint, object body,
        CancellationToken ct = default)
    {
        EnsureAuthenticated();
        ApplyAuth();

        var json = JsonSerializer.Serialize(body, MigrixJsonOptions.Compact);
        using var content = new StringContent(json,
            System.Text.Encoding.UTF8, "application/json");

        using var response = await _httpClient.PostAsync(_apiConfig.ResolveUri(endpoint), content, ct);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<T>(responseJson, MigrixJsonOptions.Compact)!;
    }

    public async Task<byte[]> PostAndDownloadAsync(string endpoint, object body,
        CancellationToken ct = default)
    {
        EnsureAuthenticated();
        ApplyAuth();

        var json = JsonSerializer.Serialize(body, MigrixJsonOptions.Compact);
        using var content = new StringContent(json,
            System.Text.Encoding.UTF8, "application/json");

        using var response = await _httpClient.PostAsync(_apiConfig.ResolveUri(endpoint), content, ct);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    public async Task<bool> PostFileAsync(string endpoint, byte[] fileData, string fileName,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        await using var ms = new MemoryStream(fileData);
        return await PostFileAsync(endpoint, ms, fileName, progress, ct);
    }

    public async Task<bool> PostFileAsync(string endpoint, Stream fileStream, string fileName,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        EnsureAuthenticated();
        ApplyAuth();

        // Ensure stream is at current position
        if (fileStream.CanSeek)
            fileStream.Position = Math.Max(0, fileStream.Position);

        using var fileContent = new ProgressableStreamContent(fileStream, progress, leaveOpen: true);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        using var form = new MultipartFormDataContent
        {
            { fileContent, "file", fileName }
        };

        using var response = await _httpClient.PostAsync(_apiConfig.ResolveUri(endpoint), form, ct);
        return response.IsSuccessStatusCode;
    }

    public async Task<T> GetAsync<T>(string endpoint, CancellationToken ct = default)
    {
        EnsureAuthenticated();
        ApplyAuth();

        using var response = await _httpClient.GetAsync(_apiConfig.ResolveUri(endpoint), ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<T>(json, MigrixJsonOptions.Compact)!;
    }
}
