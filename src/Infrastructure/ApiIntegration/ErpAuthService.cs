using System.Net.Http.Headers;
using System.Text.Json;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Shared.Json;
using Migrix.Shared.Localization;

namespace Migrix.Infrastructure.ApiIntegration;

public sealed class ErpAuthService(IHttpClientFactory httpClientFactory, IStorageService storage,
    IErpApiConfiguration apiConfig, IMigrationLogger logger) : IErpAuthService
{
    private readonly HttpClient _httpClient = httpClientFactory.CreateClient("ErpApi");

    private const string TokenFile = "erp_token.json";

    private string? _accessToken;
    private string? _refreshToken;
    private DateTime? _expiry;
    private int? _tenantId;

    public bool IsAuthenticated => _accessToken != null && _expiry > DateTime.UtcNow;
    public string? AccessToken => _accessToken;
    public string? RefreshToken => _refreshToken;
    public DateTime? TokenExpiry => _expiry;
    public int? TenantId => _tenantId;

    public async Task<YusrSignInData> SignInAsync(string userIdentifier, string password,
        CancellationToken ct = default)
    {
        var request = new YusrSignInRequest
        {
            UserIdentifier = userIdentifier,
            Password = password
        };

        var requestJson = JsonSerializer.Serialize(request, MigrixJsonOptions.Compact);
        using var content = new StringContent(requestJson,
            System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(apiConfig.ResolveUri("/api/v1/Authentication/SignIn"),
            content, ct);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(ct);
        var result = JsonSerializer.Deserialize<YusrApiResponse<YusrSignInData>>(
            responseJson, MigrixJsonOptions.Compact);

        if (result == null || !result.Succeeded || result.Data == null)
            throw new InvalidOperationException(result?.Message ?? LocalizedStrings.Get("ErrSignInFailed"));

        ApplyToken(result.Data);
        await PersistTokenAsync(result.Data);

        logger.LogInfo($"Yusr sign-in succeeded for user '{userIdentifier}' " +
            $"(tenant: {result.Data.TenantId})");

        return result.Data;
    }

    public async Task<bool> RefreshTokenAsync(CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(_refreshToken))
            return false;

        try
        {
            var payload = new { refreshToken = _refreshToken };
            var requestJson = JsonSerializer.Serialize(payload, MigrixJsonOptions.Compact);
            using var content = new StringContent(requestJson,
                System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(apiConfig.ResolveUri("/api/v1/Authentication/RefreshToken"),
                content, ct);
            if (!response.IsSuccessStatusCode)
                return false;

            var responseJson = await response.Content.ReadAsStringAsync(ct);
            var result = JsonSerializer.Deserialize<YusrApiResponse<YusrSignInData>>(
                responseJson, MigrixJsonOptions.Compact);

            if (result == null || !result.Succeeded || result.Data == null)
                return false;

            ApplyToken(result.Data);
            await PersistTokenAsync(result.Data);
            logger.LogInfo("Yusr token refreshed successfully.");
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError($"Token refresh failed: {ex.Message}",
                nameof(ErpAuthService), ex.ToString());
            return false;
        }
    }

    public async Task SignOutAsync()
    {
        _accessToken = null;
        _refreshToken = null;
        _expiry = null;
        _tenantId = null;

        var tokenPath = GetTokenPath();
        if (File.Exists(tokenPath))
        {
            try { File.Delete(tokenPath); } catch { }
        }
        logger.LogInfo("Yusr sign-out completed.");
        await Task.CompletedTask;
    }

    public async Task RestoreSessionAsync()
    {
        var tokenPath = GetTokenPath();
        if (!File.Exists(tokenPath)) return;

        try
        {
            var json = await File.ReadAllTextAsync(tokenPath);
            var data = JsonSerializer.Deserialize<StoredToken>(json);
            if (data == null) return;

            _accessToken = DecryptIfNeeded(data.AccessToken) ?? _accessToken;
            _refreshToken = DecryptIfNeeded(data.RefreshToken) ?? _refreshToken;
            _expiry = data.Expiry;
            _tenantId = data.TenantId;

            if (_httpClient.DefaultRequestHeaders.Authorization == null ||
                _httpClient.DefaultRequestHeaders.Authorization.Parameter != _accessToken)
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", _accessToken);
            }
        }
        catch (Exception ex)
        {
            logger.LogError($"Failed to restore Yusr session: {ex.Message}",
                nameof(ErpAuthService), ex.ToString());
        }
    }

    private void ApplyToken(YusrSignInData data)
    {
        _accessToken = data.AccessToken;
        _refreshToken = data.RefreshToken;
        _expiry = data.ExpireAt;
        _tenantId = data.TenantId;

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _accessToken);
    }

    private async Task PersistTokenAsync(YusrSignInData data)
    {
        try
        {
            var dir = Path.GetDirectoryName(TokenFile);
            var tokenPath = GetTokenPath();
            var stored = new StoredToken
            {
                AccessToken = storage.EncryptString(data.AccessToken),
                RefreshToken = storage.EncryptString(data.RefreshToken),
                Expiry = data.ExpireAt,
                TenantId = data.TenantId
            };
            var json = JsonSerializer.Serialize(stored, MigrixJsonOptions.Default);
            await File.WriteAllTextAsync(tokenPath, json);
        }
        catch (Exception ex)
        {
            logger.LogError($"Failed to persist token: {ex.Message}",
                nameof(ErpAuthService), ex.ToString());
        }
    }

    private string? DecryptIfNeeded(string? value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        try
        {
            return storage.DecryptString(value);
        }
        catch (InvalidOperationException)
        {
            return value;
        }
    }

    private string GetTokenPath() =>
        Path.Combine(storage.SettingsPath, TokenFile);

    private sealed record StoredToken
    {
        public string? AccessToken { get; init; }
        public string? RefreshToken { get; init; }
        public DateTime? Expiry { get; init; }
        public int? TenantId { get; init; }
    }
}
