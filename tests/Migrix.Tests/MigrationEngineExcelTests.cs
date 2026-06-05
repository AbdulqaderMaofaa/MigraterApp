using FluentAssertions;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Application.Services;
using Migrix.Domain.Enums;
using Migrix.Domain.ValueObjects;
using Moq;

namespace Migrix.Tests;

public sealed class MigrationEngineExcelTests
{
    [Fact]
    public async Task ExecuteMigrationAsync_UsesInlineFieldMappings_WhenProvided()
    {
        var extractor = new Mock<IDataExtractor>();
        extractor.Setup(e => e.GetRecordCountAsync(It.IsAny<ConnectionConfig>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1L);
        extractor.Setup(e => e.ExtractDataAsync(
                It.IsAny<ConnectionConfig>(),
                It.IsAny<string>(),
                It.IsAny<int?>(),
                It.IsAny<int>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<IProgress<int>?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new Dictionary<string, object> { ["OldCode"] = "A1", ["OldName"] = "Item" }
            ]);

        var transformer = new Mock<IDataTransformer>();
        transformer.Setup(t => t.Transform(It.IsAny<IReadOnlyList<Dictionary<string, object>>>(), It.IsAny<Migrix.Domain.Entities.MappingProfile>()))
            .Returns<IReadOnlyList<Dictionary<string, object>>, Migrix.Domain.Entities.MappingProfile>((rows, profile) =>
            [
                new Dictionary<string, object>
                {
                    [profile.MappingRules[0].TargetField] = rows[0]["OldCode"],
                    [profile.MappingRules[1].TargetField] = rows[0]["OldName"]
                }
            ]);

        var populator = new Mock<IExcelPopulator>();
        populator.Setup(p => p.WriteAsync(
                It.IsAny<Stream>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<IReadOnlyList<Dictionary<string, object>>>(),
                It.IsAny<string>(),
                It.IsAny<IProgress<int>?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var fileExport = new Mock<IFileExportService>();
        fileExport.Setup(f => f.SaveExcelFileAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("C:\\output\\saved.xlsx");

        var mappingConfig = new Mock<IMappingConfigurationService>();
        mappingConfig.Setup(m => m.AutoGenerateProfileAsync(
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ReturnsAsync(new Migrix.Domain.Entities.MappingProfile("Auto", "Products", "Products", "tpl"));

        var sourceRegistry = new Mock<IMigrationSourceRegistry>();
        sourceRegistry.Setup(r => r.GetByViewName(It.IsAny<string>()))
            .Returns(new MigrationSourceDto
            {
                SourceId = "products",
                ViewName = "Products",
                TargetColumns = ["Code", "Name"]
            });

        var validator = new ValidationService();
        var apiConfig = new Mock<IErpApiConfiguration>();
        var jobRepo = new Mock<IMigrationJobRepository>();
        jobRepo.Setup(r => r.SaveAsync(It.IsAny<MigrationJobState>())).Returns(Task.CompletedTask);

        var engine = new MigrationEngine(
            extractor.Object,
            transformer.Object,
            populator.Object,
            fileExport.Object,
            Mock.Of<IApiUploadService>(),
            mappingConfig.Object,
            sourceRegistry.Object,
            validator,
            apiConfig.Object,
            jobRepo.Object,
            new NullMigrationLogger());

        var request = new MigrationRequest
        {
            JobName = "Inline test",
            ConnectionConfig = new ConnectionConfig
            {
                Server = "localhost",
                Database = "Legacy",
                Provider = DatabaseProvider.SqlServer
            },
            LegacyTableName = "Products",
            ErpEntityName = "Products",
            ExportMode = ExportMode.LocalFile,
            OutputDirectory = Path.GetTempPath(),
            InlineFieldMappings =
            [
                new FieldMappingDto { SourceField = "OldCode", TargetField = "Code", DataType = "String", OrdinalPosition = 0 },
                new FieldMappingDto { SourceField = "OldName", TargetField = "Name", DataType = "String", OrdinalPosition = 1, IsRequired = false }
            ]
        };

        var result = await engine.ExecuteMigrationAsync(request);

        result.Status.Should().Be(MigrationStatus.Completed);
        mappingConfig.Verify(m => m.AutoGenerateProfileAsync(
            It.IsAny<IReadOnlyList<string>>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>()), Times.Never);

        transformer.Verify(t => t.Transform(
            It.IsAny<IReadOnlyList<Dictionary<string, object>>>(),
            It.Is<Migrix.Domain.Entities.MappingProfile>(p =>
                p.MappingRules.Any(r => r.SourceField == "OldCode" && r.TargetField == "Code"))),
            Times.Once);
    }
}
