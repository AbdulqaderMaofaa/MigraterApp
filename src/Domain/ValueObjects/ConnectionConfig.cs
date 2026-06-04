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

    public string ConnectionString => Provider switch
    {
        DatabaseProvider.PostgreSql => TrustedConnection
            ? $"Host={Server};Database={Database};Integrated Security=true;Timeout={ConnectionTimeoutSeconds};"
            : $"Host={Server};Database={Database};Username={UserId};Password={Password};Timeout={ConnectionTimeoutSeconds};",
        _ => TrustedConnection
            ? $"Server={Server};Database={Database};Trusted_Connection=True;TrustServerCertificate=True;Connection Timeout={ConnectionTimeoutSeconds};"
            : $"Server={Server};Database={Database};User Id={UserId};Password={Password};TrustServerCertificate=True;Connection Timeout={ConnectionTimeoutSeconds};"
    };

    public bool IsValid =>
        !string.IsNullOrWhiteSpace(Server) &&
        !string.IsNullOrWhiteSpace(Database) &&
        (TrustedConnection || (!string.IsNullOrWhiteSpace(UserId) && !string.IsNullOrWhiteSpace(Password)));
}
