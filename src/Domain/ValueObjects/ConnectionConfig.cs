using Migrix.Domain.Enums;

namespace Migrix.Domain.ValueObjects;

public sealed record ConnectionConfig
{
    public string Server { get; init; } = string.Empty;
    public string Database { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public bool TrustedConnection { get; init; }
    public int ConnectionTimeoutSeconds { get; init; } = 30;
    public DatabaseProvider Provider { get; init; } = DatabaseProvider.SqlServer;
    public bool TrustServerCertificate { get; init; }

    public bool IsValid =>
        !string.IsNullOrWhiteSpace(Server) &&
        !string.IsNullOrWhiteSpace(Database) &&
        (TrustedConnection || (!string.IsNullOrWhiteSpace(UserId) && !string.IsNullOrWhiteSpace(Password)));
}
