using System.IO;
using System.Linq;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Entities;
using Migrix.Domain.Enums;
using Migrix.Shared.Localization;

namespace Migrix.Application.Services;

public sealed class MigrationEngine(
    IDataExtractor extractor,
    IDataTransformer transformer,
    IExcelTemplateService templateService,
    IExcelPopulator populator,
    IFileExportService fileExport,
    IApiUploadService apiUpload,
    IMappingConfigurationService mappingConfig,
    IValidationService validator,
    IErpApiConfiguration apiConfig,
    IMigrationJobRepository jobRepository,
    IMigrationLogger logger) : IMigrationEngine
{
    private const int ExtractBatchSize = 1000;

    public async Task<MigrationResult> PreviewMigrationAsync(MigrationRequest request,
        CancellationToken ct = default)
    {
        ApplyApiBaseUrl(request);
        logger.LogInfo($"Preview migration started for table: {request.LegacyTableName}");

        try
        {
            var data = await extractor.ExtractDataAsync(
                request.ConnectionConfig,
                request.LegacyTableName,
                maxRecords: 10,
                ct: ct);

            var profile = await LoadMappingProfileAsync(request, data);
            var fieldMappings = ToFieldMappings(profile);

            var validationResults = validator.ValidateDataset(data, fieldMappings);
            var totalErrors = validationResults.Sum(r => r.ErrorCount);
            if (totalErrors > 0)
            {
                return new MigrationResult
                {
                    JobId = Guid.NewGuid(),
                    JobName = request.JobName,
                    Status = MigrationStatus.Failed,
                    ErrorMessage = LocalizedStrings.Format("ErrPreviewValidationFailed", totalErrors),
                    TotalRecords = data.Count,
                    FailedRecords = totalErrors,
                    StartedAt = DateTime.UtcNow,
                    CompletedAt = DateTime.UtcNow
                };
            }

            var transformed = transformer.Transform(data, profile);

            return new MigrationResult
            {
                JobId = Guid.NewGuid(),
                JobName = request.JobName,
                Status = MigrationStatus.Completed,
                TotalRecords = data.Count,
                ProcessedRecords = transformed.Count,
                StartedAt = DateTime.UtcNow,
                CompletedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            logger.LogError($"Preview failed: {ex.Message}", nameof(MigrationEngine), ex.ToString());
            return new MigrationResult
            {
                JobId = Guid.NewGuid(),
                JobName = request.JobName,
                Status = MigrationStatus.Failed,
                ErrorMessage = ex.Message,
                StartedAt = DateTime.UtcNow,
                CompletedAt = DateTime.UtcNow
            };
        }
    }

    public async Task<MigrationResult> ExecuteMigrationAsync(MigrationRequest request,
        IProgress<ProgressInfo>? progress = null, CancellationToken ct = default)
    {
        ApplyApiBaseUrl(request);
        var startedAt = DateTime.UtcNow;
        var jobState = MigrationJobMapper.FromRequest(request, AppWizardStep.Progress);
        jobState.Status = MigrationStatus.Extracting;
        jobState.StartedAt = startedAt;
        await jobRepository.SaveAsync(jobState);

        logger.LogInfo($"Migration '{request.JobName}' started.");

        try
        {
            progress?.Report(new ProgressInfo
            {
                Stage = "Extracting", Current = 0, Total = 1,
                StatusMessage = LocalizedStrings.Format("MsgConnectingLegacy", request.ConnectionConfig.Server)
            });

            var recordCount = await extractor.GetRecordCountAsync(
                request.ConnectionConfig, request.LegacyTableName, ct);

            var totalRecords = request.MaxRecords.HasValue
                ? Math.Min(recordCount, request.MaxRecords.Value)
                : recordCount;

            logger.LogInfo($"Extracting {totalRecords} records from {request.LegacyTableName} in batches of {ExtractBatchSize}");

            MappingProfile? profile = null;
            var fieldMappings = new List<FieldMappingDto>();
            var transformedData = new List<Dictionary<string, object>>();
            int failedCount = 0;
            int totalErrors = 0;
            int extracted = 0;

            for (int offset = 0; offset < totalRecords; offset += ExtractBatchSize)
            {
                ct.ThrowIfCancellationRequested();
                var batchLimit = (int)Math.Min(ExtractBatchSize, totalRecords - offset);

                progress?.Report(new ProgressInfo
                {
                    Stage = "Extracting",
                    Current = extracted,
                    Total = (int)totalRecords,
                    StatusMessage = LocalizedStrings.Format("MsgExtractingBatch", offset)
                });

                var rawBatch = await extractor.ExtractDataAsync(
                    request.ConnectionConfig,
                    request.LegacyTableName,
                    maxRecords: batchLimit,
                    offset: offset,
                    ct: ct);

                if (rawBatch.Count == 0)
                    break;

                profile ??= await LoadMappingProfileAsync(request, rawBatch);
                if (fieldMappings.Count == 0)
                    fieldMappings = ToFieldMappings(profile);

                progress?.Report(new ProgressInfo
                {
                    Stage = "Validating",
                    Current = extracted,
                    Total = (int)totalRecords,
                    StatusMessage = LocalizedStrings.Get("MsgValidatingBatch")
                });

                var validationResults = validator.ValidateDataset(rawBatch, fieldMappings);
                var batchErrors = validationResults.Sum(r => r.ErrorCount);
                var batchWarnings = validationResults.Sum(r => r.WarningCount);
                totalErrors += batchErrors;

                if (batchErrors > 0 || batchWarnings > 0)
                {
                    foreach (var vr in validationResults)
                    {
                        foreach (var err in vr.Errors)
                        {
                            logger.LogWarning($"Validation [{err.Severity}] record {err.RecordIndex}: {err.Field} - {err.Message}");
                            if (err.Severity == ValidationSeverity.Error)
                                failedCount++;
                        }
                    }
                }

                if (batchErrors > 0)
                {
                    var failResult = new MigrationResult
                    {
                        JobId = jobState.Id,
                        JobName = request.JobName,
                        Status = MigrationStatus.Failed,
                        TotalRecords = extracted + rawBatch.Count,
                        ProcessedRecords = transformedData.Count,
                        FailedRecords = failedCount,
                        ErrorMessage = LocalizedStrings.Format("ErrValidationAborted", totalErrors),
                        StartedAt = startedAt,
                        CompletedAt = DateTime.UtcNow
                    };
                    MigrationJobMapper.ApplyResult(jobState, failResult);
                    await jobRepository.SaveAsync(jobState);
                    return failResult;
                }

                progress?.Report(new ProgressInfo
                {
                    Stage = "Transforming",
                    Current = extracted,
                    Total = (int)totalRecords,
                    StatusMessage = LocalizedStrings.Get("MsgTransformingBatch")
                });

                var transformedBatch = transformer.Transform(rawBatch, profile!);
                transformedData.AddRange(transformedBatch);
                extracted += rawBatch.Count;

                if (rawBatch.Count < batchLimit)
                    break;
            }

            logger.LogInfo($"Transformed {transformedData.Count} records.");

            var excelProgress = new Progress<int>(current =>
            {
                progress?.Report(new ProgressInfo
                {
                    Stage = "Populating Excel",
                    Current = current,
                    Total = transformedData.Count,
                    StatusMessage = LocalizedStrings.Format("MsgWritingRow", current, transformedData.Count),
                    Elapsed = DateTime.UtcNow - startedAt
                });
            });

            bool useTemplate = !string.IsNullOrWhiteSpace(request.TemplateId);
            string tempFilePath = Path.Combine(Path.GetTempPath(), $"migrix_{Guid.NewGuid():N}.xlsx");

            try
            {
                await using (var outStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    if (useTemplate)
                    {
                        progress?.Report(new ProgressInfo
                        {
                            Stage = "Populating Excel",
                            Current = 0,
                            Total = 1,
                            StatusMessage = LocalizedStrings.Format("MsgDownloadingTemplate", request.TemplateId ?? string.Empty)
                        });

                        var templateData = await templateService.DownloadTemplateAsync(request.TemplateId!, ct);
                        logger.LogInfo($"Template '{request.TemplateId}' downloaded ({templateData.Length} bytes).");

                        await using var templateStream = new MemoryStream(templateData);
                        await populator.PopulateTemplateAsync(outStream, templateStream, transformedData,
                            rowProgress: excelProgress, ct: ct).ConfigureAwait(false);
                    }
                    else
                    {
                        progress?.Report(new ProgressInfo
                        {
                            Stage = "Populating Excel",
                            Current = 0,
                            Total = 1,
                            StatusMessage = LocalizedStrings.Get("MsgGeneratingExcel")
                        });

                        await populator.GenerateExcelFromScratchAsync(outStream, transformedData,
                            rowProgress: excelProgress, ct: ct).ConfigureAwait(false);
                    }

                    await outStream.FlushAsync(ct).ConfigureAwait(false);
                    if (outStream.CanSeek)
                        outStream.Position = 0;
                }

                string? localPath = null;
                bool uploaded = false;

                if (request.ExportMode == ExportMode.LocalFile || request.ExportMode == ExportMode.Both)
                {
                    progress?.Report(new ProgressInfo
                    {
                        Stage = "Exporting",
                        Current = 1,
                        Total = 1,
                        StatusMessage = LocalizedStrings.Get("MsgSavingExcel")
                    });

                    var fileName = $"{request.ErpEntityName}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    await using var readStream = new FileStream(tempFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    localPath = await fileExport.SaveExcelFileAsync(readStream, fileName, request.OutputDirectory, ct).ConfigureAwait(false);
                    logger.LogInfo($"File saved: {localPath}");
                }

                if (request.ExportMode == ExportMode.ApiUpload || request.ExportMode == ExportMode.Both)
                {
                    progress?.Report(new ProgressInfo
                    {
                        Stage = "Uploading",
                        Current = 0,
                        Total = 1,
                        StatusMessage = LocalizedStrings.Get("MsgUploadingApi")
                    });

                    var uploadProgress = new Progress<double>(pct =>
                    {
                        var clamped = Math.Max(0.0, Math.Min(100.0, pct));
                        progress?.Report(new ProgressInfo
                        {
                            Stage = "Uploading",
                            Current = (int)clamped,
                            Total = 100,
                            StatusMessage = LocalizedStrings.Format("MsgUploadProgress", clamped.ToString("F0"))
                        });
                    });

                    var fileName = $"{request.ErpEntityName}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    await using var readStream = new FileStream(tempFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    uploaded = await apiUpload.UploadFileAsync(readStream, fileName, request.TemplateId ?? string.Empty, uploadProgress, ct).ConfigureAwait(false);
                    logger.LogInfo(uploaded ? "File uploaded successfully." : "File upload failed.");
                }

                var status = DetermineFinalStatus(request.ExportMode, totalErrors, uploaded);
                var result = new MigrationResult
                {
                    JobId = jobState.Id,
                    JobName = request.JobName,
                    Status = status,
                    TotalRecords = transformedData.Count,
                    ProcessedRecords = transformedData.Count,
                    FailedRecords = failedCount,
                    OutputFilePath = localPath,
                    FileUploaded = uploaded,
                    ErrorMessage = status == MigrationStatus.Failed ? LocalizedStrings.Get("ErrApiUploadFailed") : null,
                    StartedAt = startedAt,
                    CompletedAt = DateTime.UtcNow
                };

                MigrationJobMapper.ApplyResult(jobState, result);
                await jobRepository.SaveAsync(jobState);

                progress?.Report(new ProgressInfo
                {
                    Stage = "Completed",
                    Current = 1,
                    Total = 1,
                    StatusMessage = status switch
                    {
                        MigrationStatus.Completed => LocalizedStrings.Get("MsgMigrationCompleted"),
                        MigrationStatus.PartiallyCompleted => LocalizedStrings.Format("MsgMigrationPartial", totalErrors),
                        MigrationStatus.Failed => LocalizedStrings.Get("MsgMigrationFailedUpload"),
                        _ => LocalizedStrings.Get("MsgMigrationFinished")
                    }
                });

                logger.LogInfo($"Migration '{request.JobName}' finished with status {status}.");
                return result;
            }
            finally
            {
                try
                {
                    if (File.Exists(tempFilePath))
                        File.Delete(tempFilePath);
                }
                catch (Exception ex)
                {
                    logger.LogWarning($"Failed to delete temp file: {ex.Message}");
                }
            }
        }
        catch (OperationCanceledException)
        {
            var cancelled = new MigrationResult
            {
                JobId = jobState.Id,
                JobName = request.JobName,
                Status = MigrationStatus.Cancelled,
                StartedAt = startedAt,
                CompletedAt = DateTime.UtcNow
            };
            MigrationJobMapper.ApplyResult(jobState, cancelled);
            await jobRepository.SaveAsync(jobState);
            logger.LogWarning("Migration was cancelled by user.");
            return cancelled;
        }
        catch (Exception ex)
        {
            var failed = new MigrationResult
            {
                JobId = jobState.Id,
                JobName = request.JobName,
                Status = MigrationStatus.Failed,
                ErrorMessage = ex.Message,
                StartedAt = startedAt,
                CompletedAt = DateTime.UtcNow
            };
            MigrationJobMapper.ApplyResult(jobState, failed);
            await jobRepository.SaveAsync(jobState);
            logger.LogError($"Migration failed: {ex.Message}", nameof(MigrationEngine), ex.ToString());
            return failed;
        }
    }

    private void ApplyApiBaseUrl(MigrationRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.ApiBaseUrl))
            apiConfig.SetBaseUrl(request.ApiBaseUrl);
    }

    private static MigrationStatus DetermineFinalStatus(ExportMode exportMode, int validationErrors, bool uploaded)
    {
        var requiresUpload = exportMode is ExportMode.ApiUpload or ExportMode.Both;
        if (requiresUpload && !uploaded)
            return MigrationStatus.Failed;
        if (validationErrors > 0)
            return MigrationStatus.PartiallyCompleted;
        return MigrationStatus.Completed;
    }

    private static List<FieldMappingDto> ToFieldMappings(MappingProfile profile) =>
        profile.MappingRules.Select(r => new FieldMappingDto
        {
            SourceField = r.SourceField,
            TargetField = r.TargetField,
            DataType = r.DataType.ToString(),
            DefaultValue = r.DefaultValue,
            IsRequired = r.IsRequired,
            OrdinalPosition = r.OrdinalPosition
        }).ToList();

    private async Task<MappingProfile> LoadMappingProfileAsync(MigrationRequest request,
        IReadOnlyList<Dictionary<string, object>> sampleData)
    {
        if (request.MappingProfileId.HasValue)
            return await mappingConfig.GetProfileByIdAsync(request.MappingProfileId.Value);

        var sourceFields = sampleData.Count > 0
            ? sampleData[0].Keys.ToList()
            : [];
        return await mappingConfig.AutoGenerateProfileAsync(
            sourceFields, request.LegacyTableName, request.ErpEntityName, request.TemplateId!);
    }
}
