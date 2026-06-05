using FluentAssertions;
using Migrix.Application.DTOs;
using Migrix.Application.Services;

namespace Migrix.Tests;

public sealed class ValidationServiceTests
{
    private readonly ValidationService _sut = new();

    [Fact]
    public void ValidateRecord_UsesSourceField_OnRawData()
    {
        var record = new Dictionary<string, object> { ["CustomerId"] = 42 };
        var mappings = new List<FieldMappingDto>
        {
            new()
            {
                SourceField = "CustomerId",
                TargetField = "Id",
                DataType = "Integer",
                IsRequired = true
            }
        };

        var errors = _sut.ValidateRecord(record, mappings);

        errors.Should().BeEmpty();
    }

    [Fact]
    public void ValidateRecord_ReportsMissingRequiredSourceField()
    {
        var record = new Dictionary<string, object>();
        var mappings = new List<FieldMappingDto>
        {
            new()
            {
                SourceField = "CustomerId",
                TargetField = "Id",
                DataType = "Integer",
                IsRequired = true
            }
        };

        var errors = _sut.ValidateRecord(record, mappings);

        errors.Should().ContainSingle()
            .Which.Field.Should().Be("CustomerId");
    }

    [Fact]
    public void ValidateRecord_AcceptsNumberAliasForInteger()
    {
        var record = new Dictionary<string, object> { ["Qty"] = "10" };
        var mappings = new List<FieldMappingDto>
        {
            new()
            {
                SourceField = "Qty",
                TargetField = "Quantity",
                DataType = "Number"
            }
        };

        var errors = _sut.ValidateRecord(record, mappings);

        errors.Should().BeEmpty();
    }
}
