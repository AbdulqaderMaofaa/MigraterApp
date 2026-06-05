using Migrix.Application.DTOs;
using Migrix.Domain.Entities;
using Migrix.Domain.Enums;

namespace Migrix.Application.Services;

public static class MigrationJobMapper
{
    public static MigrationJobState FromRequest(MigrationRequest request, AppWizardStep step = AppWizardStep.Export)
    {
        return new MigrationJobState
        {
            Request = request,
            Status = MigrationStatus.Pending,
            LastWizardStep = step
        };
    }

    public static MigrationRequest ToRequest(MigrationJobState state)
    {
        if (string.IsNullOrWhiteSpace(state.Request.JobName))
            state.Request.JobName = "Resumed Migration";
        return state.Request;
    }

    public static void ApplyResult(MigrationJobState state, MigrationResult result)
    {
        state.Status = result.Status;
        state.StartedAt = result.StartedAt;
        state.CompletedAt = result.CompletedAt;
        state.TotalRecords = result.TotalRecords;
        state.ProcessedRecords = result.ProcessedRecords;
        state.FailedRecords = result.FailedRecords;
        state.OutputFilePath = result.OutputFilePath;
        state.ErrorMessage = result.ErrorMessage;
        state.LastWizardStep = result.Status is MigrationStatus.Completed or MigrationStatus.PartiallyCompleted
            ? AppWizardStep.Result
            : AppWizardStep.Export;
    }

    public static bool IsResumable(MigrationJobState state) =>
        state.Status is MigrationStatus.Pending
            or MigrationStatus.Cancelled
            or MigrationStatus.Failed
            or MigrationStatus.Extracting
            or MigrationStatus.Transforming;
}
