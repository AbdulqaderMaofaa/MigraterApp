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
    public void GetByViewName_FindsProductsView()
    {
        var sut = new MigrationSourceRegistry(new NullMigrationLogger());
        var source = sut.GetByViewName("vw_Migrix_Products");

        source.Should().NotBeNull("Products mapping seed must exist");
        source!.ViewName.Should().Be("vw_Migrix_Products");
        source.TargetColumns.Should().NotBeEmpty();
        source.OrderByClause.Should().Contain("code");
    }
}
