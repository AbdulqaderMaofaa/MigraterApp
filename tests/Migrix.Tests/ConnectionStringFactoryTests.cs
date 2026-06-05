using FluentAssertions;
using Migrix.Domain.Enums;
using Migrix.Domain.ValueObjects;
using Migrix.Infrastructure.DataAccess;

namespace Migrix.Tests;

public sealed class ConnectionStringFactoryTests
{
    private readonly ConnectionStringFactory _sut = new();

    [Fact]
    public void Build_SqlServer_DoesNotEnableTrustServerCertificateByDefault()
    {
        var config = new ConnectionConfig
        {
            Server = "localhost",
            Database = "LegacyDb",
            UserId = "sa",
            Password = "secret",
            Provider = DatabaseProvider.SqlServer
        };

        var connectionString = _sut.Build(config);

        connectionString.Should().Contain("Trust Server Certificate=False");
    }

    [Fact]
    public void Build_PostgreSql_EscapesSemicolonInPassword()
    {
        var config = new ConnectionConfig
        {
            Server = "localhost",
            Database = "legacy",
            UserId = "postgres",
            Password = "p;ass=word",
            Provider = DatabaseProvider.PostgreSql
        };

        var connectionString = _sut.Build(config);

        connectionString.Should().Contain("Password=\"p;ass=word\"");
    }
}
