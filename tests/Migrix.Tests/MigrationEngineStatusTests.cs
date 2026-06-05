using FluentAssertions;
using Migrix.Application.Services;
using Migrix.Domain.Enums;

namespace Migrix.Tests;

public sealed class MigrationEngineStatusTests
{
    [Theory]
    [InlineData(ExportMode.ApiUpload, 0, false, MigrationStatus.Failed)]
    [InlineData(ExportMode.Both, 0, false, MigrationStatus.Failed)]
    [InlineData(ExportMode.LocalFile, 2, false, MigrationStatus.PartiallyCompleted)]
    [InlineData(ExportMode.LocalFile, 0, false, MigrationStatus.Completed)]
    [InlineData(ExportMode.ApiUpload, 0, true, MigrationStatus.Completed)]
    public void DetermineFinalStatus_ReturnsExpectedStatus(
        ExportMode mode, int validationErrors, bool uploaded, MigrationStatus expected)
    {
        var method = typeof(MigrationEngine).GetMethod(
            "DetermineFinalStatus",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        method.Should().NotBeNull();
        var status = (MigrationStatus)method!.Invoke(null, [mode, validationErrors, uploaded])!;

        status.Should().Be(expected);
    }
}
