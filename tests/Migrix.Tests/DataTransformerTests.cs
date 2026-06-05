using FluentAssertions;
using Migrix.Domain.Entities;
using Migrix.Domain.Enums;
using Migrix.Infrastructure.DataAccess;

namespace Migrix.Tests;

public sealed class DataTransformerTests
{
    private readonly DataTransformer _sut = new();

    [Fact]
    public void Transform_MapsSourceFieldsToTargetFields()
    {
        var profile = new MappingProfile("test", "Customers", "Customer", "template");
        profile.AddRule(new MappingRule("CustomerId", "Id", MappingDataType.Integer, 0));
        profile.AddRule(new MappingRule("CustomerName", "Name", MappingDataType.String, 1));

        var source = new List<Dictionary<string, object>>
        {
            new()
            {
                ["CustomerId"] = 1L,
                ["CustomerName"] = "Acme"
            }
        };

        var result = _sut.Transform(source, profile);

        result.Should().ContainSingle();
        result[0]["Id"].Should().Be(1L);
        result[0]["Name"].Should().Be("Acme");
    }
}
