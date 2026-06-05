using FluentAssertions;
using Migrix.Application.DTOs;
using Migrix.Application.Services;
using Migrix.Domain.Enums;
using Migrix.Domain.ValueObjects;

namespace Migrix.Tests;

public sealed class MigrationJobMapperTests
{
    [Fact]
    public void FromRequest_SetsPendingStatusAndWizardStep()
    {
        var request = new MigrationRequest
        {
            JobName = "Test",
            ConnectionConfig = new ConnectionConfig { Server = "localhost", Database = "db" },
            LegacyTableName = "Customers"
        };

        var state = MigrationJobMapper.FromRequest(request, AppWizardStep.Mapping);

        state.Status.Should().Be(MigrationStatus.Pending);
        state.LastWizardStep.Should().Be(AppWizardStep.Mapping);
        state.Request.Should().BeSameAs(request);
    }

    [Theory]
    [InlineData(MigrationStatus.Pending, true)]
    [InlineData(MigrationStatus.Failed, true)]
    [InlineData(MigrationStatus.Completed, false)]
    [InlineData(MigrationStatus.Exporting, false)]
    public void IsResumable_ReturnsExpected(MigrationStatus status, bool expected)
    {
        var state = new MigrationJobState { Status = status };

        MigrationJobMapper.IsResumable(state).Should().Be(expected);
    }

    [Fact]
    public void ApplyResult_SetsResultStepWhenCompleted()
    {
        var state = new MigrationJobState();
        var result = new MigrationResult
        {
            Status = MigrationStatus.Completed,
            TotalRecords = 10,
            ProcessedRecords = 10
        };

        MigrationJobMapper.ApplyResult(state, result);

        state.LastWizardStep.Should().Be(AppWizardStep.Result);
        state.TotalRecords.Should().Be(10);
    }

    [Fact]
    public void ToRequest_FillsDefaultJobNameWhenEmpty()
    {
        var state = new MigrationJobState
        {
            Request = new MigrationRequest { JobName = "" }
        };

        var request = MigrationJobMapper.ToRequest(state);

        request.JobName.Should().Be("Resumed Migration");
    }
}
