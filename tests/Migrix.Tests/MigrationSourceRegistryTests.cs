using FluentAssertions;
using Migrix.Application.Services;

namespace Migrix.Tests;

public sealed class MigrationSourceRegistryTests
{
    [Fact]
    public void GetSourcesForBulkExport_ExcludesOptionalByDefault()
    {
        var sut = new MigrationSourceRegistry(new NullMigrationLogger());
        var all = sut.GetAllSources();
        all.Should().NotBeEmpty("Bundled mapping seeds must be available (docs/mappings or SeedData/Mappings)");

        var bulk = sut.GetSourcesForBulkExport(includeOptional: false);
        bulk.Should().NotContain(s => s.IsOptional);
        bulk.Should().BeInAscendingOrder(s => s.ExportOrder);
    }

    [Fact]
    public void GetByViewName_FindsProductsSource()
    {
        var sut = new MigrationSourceRegistry(new NullMigrationLogger());
        var source = sut.GetByViewName("Products");

        source.Should().NotBeNull("Products mapping seed must exist");
        source!.ViewName.Should().Be("Products");
        source.SourceTable.Should().Be("NS_INV_ITM_MST");
        source.SourceQuery.Should().NotBeNullOrWhiteSpace();
        source.TargetColumns.Should().NotBeEmpty();
        source.OrderByClause.Should().Contain("code");
    }
}
