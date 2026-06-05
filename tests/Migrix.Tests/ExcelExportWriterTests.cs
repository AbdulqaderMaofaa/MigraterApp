using ClosedXML.Excel;
using FluentAssertions;
using Migrix.Infrastructure.ExcelProcessing;

namespace Migrix.Tests;

public sealed class ExcelExportWriterTests
{
    [Fact]
    public async Task WriteAsync_WritesHeadersInOrder_EvenWhenRowsEmpty()
    {
        var sut = new ExcelPopulator(new NullMigrationLogger());
        var headers = new[] { "nameAr", "code", "salesPrice" };
        var rows = new List<Dictionary<string, object>>();

        var bytes = await sut.WriteAsync(headers, rows);

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheet("Data");

        sheet.Cell(1, 1).GetString().Should().Be("nameAr");
        sheet.Cell(1, 2).GetString().Should().Be("code");
        sheet.Cell(1, 3).GetString().Should().Be("salesPrice");
        sheet.LastRowUsed()?.RowNumber().Should().Be(1);
    }

    [Fact]
    public async Task WriteAsync_WritesRowValuesByHeaderName()
    {
        var sut = new ExcelPopulator(new NullMigrationLogger());
        var headers = new[] { "nameAr", "code" };
        var rows = new List<Dictionary<string, object>>
        {
            new() { ["code"] = "P1", ["nameAr"] = "منتج" },
            new() { ["code"] = "P2", ["nameAr"] = "منتج 2" }
        };

        var bytes = await sut.WriteAsync(headers, rows);

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheet("Data");

        sheet.Cell(2, 1).GetString().Should().Be("منتج");
        sheet.Cell(2, 2).GetString().Should().Be("P1");
        sheet.Cell(3, 1).GetString().Should().Be("منتج 2");
        sheet.Cell(3, 2).GetString().Should().Be("P2");
    }
}
