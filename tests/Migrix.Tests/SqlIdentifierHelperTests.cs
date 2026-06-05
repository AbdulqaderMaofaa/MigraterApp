using FluentAssertions;
using Migrix.Domain.Enums;
using Migrix.Shared.Helpers;

namespace Migrix.Tests;

public sealed class SqlIdentifierHelperTests
{
    [Fact]
    public void GetQualifiedTableName_QuotesSqlServerTable()
    {
        var name = SqlIdentifierHelper.GetQualifiedTableName("Customers", DatabaseProvider.SqlServer);

        name.Should().Be("[dbo].[Customers]");
    }

    [Fact]
    public void GetQualifiedTableName_QuotesPostgreSqlTable()
    {
        var name = SqlIdentifierHelper.GetQualifiedTableName("customers", DatabaseProvider.PostgreSql);

        name.Should().Be("\"public\".\"customers\"");
    }

    [Fact]
    public void QuoteIdentifier_RejectsUnsafeIdentifiers()
    {
        var act = () => SqlIdentifierHelper.QuoteIdentifier("bad];drop", DatabaseProvider.SqlServer);

        act.Should().Throw<ArgumentException>();
    }
}
