using Migrix.Application.DTOs;

namespace Migrix.Application.Interfaces;

public interface IErpAuthService
{
    bool IsAuthenticated { get; }
    string? AccessToken { get; }
    string? RefreshToken { get; }
    DateTime? TokenExpiry { get; }
    int? TenantId { get; }

    Task<YusrSignInData> SignInAsync(string userIdentifier, string password,
        CancellationToken ct = default);
    Task<bool> RefreshTokenAsync(CancellationToken ct = default);
    Task SignOutAsync();
    Task RestoreSessionAsync();
}
