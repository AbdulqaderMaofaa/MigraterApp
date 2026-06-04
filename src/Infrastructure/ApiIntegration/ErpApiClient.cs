using System.Net.Http.Headers;
using System.Text.Json;
using Migrix.Application.Interfaces;

namespace Migrix.Infrastructure.ApiIntegration;

public sealed class ErpApiClient : IErpApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IErpAuthService _auth;
    private readonly IMigrationLogger _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public ErpApiClient(IHttpClientFactory httpClientFactory, IErpAuthService auth,
        IMigrationLogger logger)
    {
        _httpClient = httpClientFactory.CreateClient("ErpApi");
        _auth = auth;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    private void ApplyAuth()
    {
        if (_auth.IsAuthenticated && _auth.AccessToken != null)
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.AccessToken);
    }

    private void EnsureAuthenticated()
    {
        if (!_auth.IsAuthenticated)
            throw new UnauthorizedAccessException("Yusr API requires sign-in first.");
    }

    public async Task<T> PostAsync<T>(string endpoint, object body,
        CancellationToken ct = default)
    {
        EnsureAuthenticated();
        ApplyAuth();

        var json = JsonSerializer.Serialize(body, _jsonOptions);
        using var content = new StringContent(json,
            System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(endpoint, content, ct);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<T>(responseJson, _jsonOptions)!;
    }

    public async Task<byte[]> PostAndDownloadAsync(string endpoint, object body,
        CancellationToken ct = default)
    {
        EnsureAuthenticated();
        ApplyAuth();

        var json = JsonSerializer.Serialize(body, _jsonOptions);
        using var content = new StringContent(json,
            System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(endpoint, content, ct);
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

        var response = await _httpClient.PostAsync(endpoint, form, ct);
        return response.IsSuccessStatusCode;
    }

    public async Task<T> GetAsync<T>(string endpoint, CancellationToken ct = default)
    {
        EnsureAuthenticated();
        ApplyAuth();

        var response = await _httpClient.GetAsync(endpoint, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<T>(json, _jsonOptions)!;
    }
}
