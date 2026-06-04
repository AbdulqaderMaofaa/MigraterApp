using System.Text.Json.Serialization;

namespace Migrix.Application.DTOs;

public sealed record YusrApiResponse<T>
{
    [JsonPropertyName("statusCode")]
    public string StatusCode { get; init; } = string.Empty;

    [JsonPropertyName("data")]
    public T Data { get; init; } = default!;

    [JsonPropertyName("succeeded")]
    public bool Succeeded { get; init; }

    [JsonPropertyName("errorCode")]
    public string ErrorCode { get; init; } = string.Empty;

    [JsonPropertyName("errors")]
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    [JsonPropertyName("elapsedTime")]
    public int ElapsedTime { get; init; }
}

public sealed record YusrSignInRequest
{
    [JsonPropertyName("userIdentifier")]
    public string UserIdentifier { get; init; } = string.Empty;

    [JsonPropertyName("password")]
    public string Password { get; init; } = string.Empty;
}

public sealed record YusrSignInData
{
    [JsonPropertyName("accessToken")]
    public string AccessToken { get; init; } = string.Empty;

    [JsonPropertyName("refreshToken")]
    public string RefreshToken { get; init; } = string.Empty;

    [JsonPropertyName("expireAt")]
    public DateTime ExpireAt { get; init; }

    [JsonPropertyName("tenantId")]
    public int TenantId { get; init; }

    [JsonPropertyName("tenantStatus")]
    public string TenantStatus { get; init; } = string.Empty;

    [JsonPropertyName("validUpto")]
    public DateTime ValidUpto { get; init; }

    [JsonPropertyName("requiresTwoFactor")]
    public bool RequiresTwoFactor { get; init; }
}

public sealed record YusrGenerateTemplateRequest
{
    [JsonPropertyName("dataType")]
    public string DataType { get; init; } = string.Empty;
}
