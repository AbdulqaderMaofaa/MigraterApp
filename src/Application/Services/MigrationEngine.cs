using System.IO;
using System.Text.Json;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Entities;
using Migrix.Domain.Enums;
using Migrix.Shared.Json;
using Migrix.Shared.Localization;
using Migrix.Domain.ValueObjects;

namespace Migrix.Application.Services;

public sealed class MigrationEngine(
    IDataExtractor extractor,
    IDataTransformer transformer,
    IExcelPopulator populator,
    IFileExportService fileExport,
    IApiUploadService apiUpload,
    IMappingConfigurationService mappingConfig,
    IMigrationSourceRegistry sourceRegistry,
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
        logger.LogInfo($"Preview migration started for view: {request.LegacyTableName}");

        try
        {
            var source = sourceRegistry.GetByViewName(request.LegacyTableName);
            var orderBy = source?.OrderByClause;
            var sourceQuery = source?.SourceQuery;

            var data = await extractor.ExtractDataAsync(
                request.ConnectionConfig,
                request.LegacyTableName,
                maxRecords: 10,
                orderByClause: orderBy,
                sourceQuery: sourceQuery,
                ct: ct);

            var profile = await LoadMappingProfileAsync(request, data);
            var fieldMappings = ToFieldMappings(profile);

            var sourceValidation = validator.ValidateDataset(data, fieldMappings);
            var sourceErrors = sourceValidation.Sum(r => r.ErrorCount);
            if (sourceErrors > 0)
            {
                return new MigrationResult
                {
                    JobId = Guid.NewGuid(),
                    JobName = request.JobName,
                    Status = MigrationStatus.Failed,
                    ErrorMessage = LocalizedStrings.Format("ErrPreviewValidationFailed", sourceErrors),
                    TotalRecords = data.Count,
                    FailedRecords = sourceErrors,
                    StartedAt = DateTime.UtcNow,
                    CompletedAt = DateTime.UtcNow
                };
            }

            var transformed = transformer.Transform(data, profile);
            var targetColumns = GetTargetColumns(source, profile);
            var exportValidation = validator.ValidateExportRows(transformed, fieldMappings);
            var exportErrors = exportValidation.Sum(r => r.ErrorCount);
            if (exportErrors > 0)
            {
                return new MigrationResult
                {
                    JobId = Guid.NewGuid(),
                    JobName = request.JobName,
                    Status = MigrationStatus.Failed,
                    ErrorMessage = LocalizedStrings.Format("ErrPreviewValidationFailed", exportErrors),
                    TotalRecords = data.Count,
                    FailedRecords = exportErrors,
                    StartedAt = DateTime.UtcNow,
                    CompletedAt = DateTime.UtcNow
                };
            }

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
            var source = sourceRegistry.GetByViewName(request.LegacyTableName);
            var orderBy = source?.OrderByClause;
            var sourceQuery = source?.SourceQuery;
            var targetColumns = source?.TargetColumns.ToList() ?? [];

            progress?.Report(new ProgressInfo
            {
                Stage = "Extracting", Current = 0, Total = 1,
                StatusMessage = LocalizedStrings.Format("MsgConnectingLegacy", request.ConnectionConfig.Server)
            });

            var recordCount = await extractor.GetRecordCountAsync(
                request.ConnectionConfig, request.LegacyTableName, sourceQuery, ct);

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
                    orderByClause: orderBy,
                    sourceQuery: sourceQuery,
                    ct: ct);

                if (rawBatch.Count == 0)
                    break;

                profile ??= await LoadMappingProfileAsync(request, rawBatch);
                if (fieldMappings.Count == 0)
                    fieldMappings = ToFieldMappings(profile);
                if (targetColumns.Count == 0)
                    targetColumns = [.. GetTargetColumns(source, profile)];

                progress?.Report(new ProgressInfo
                {
                    Stage = "Transforming",
                    Current = extracted,
                    Total = (int)totalRecords,
                    StatusMessage = LocalizedStrings.Get("MsgTransformingBatch")
                });

                var transformedBatch = transformer.Transform(rawBatch, profile!);

                var exportValidation = validator.ValidateExportRows(transformedBatch, fieldMappings);
                var batchExportErrors = exportValidation.Sum(r => r.ErrorCount);
                totalErrors += batchExportErrors;

                IReadOnlyList<Dictionary<string, object>> acceptedBatch = transformedBatch;
                if (batchExportErrors > 0)
                {
                    foreach (var vr in exportValidation)
                    {
                        foreach (var err in vr.Errors)
                        {
                            logger.LogWarning($"Export validation record {err.RecordIndex}: {err.Field} - {err.Message}");
                            failedCount++;
                        }
                    }

                    if (request.ExportMode == ExportMode.LocalFile)
                    {
                        acceptedBatch = FilterValidExportRows(transformedBatch, exportValidation);
                    }
                    else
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
                }

                if (acceptedBatch.Count == 0)
                {
                    extracted += rawBatch.Count;
                    if (rawBatch.Count < batchLimit)
                        break;
                    continue;
                }

                transformedData.AddRange(acceptedBatch);
                extracted += rawBatch.Count;

                if (rawBatch.Count < batchLimit)
                    break;
            }

            logger.LogInfo($"Transformed {transformedData.Count} records.");

            if (transformedData.Count == 0)
            {
                var noDataResult = new MigrationResult
                {
                    JobId = jobState.Id,
                    JobName = request.JobName,
                    Status = MigrationStatus.Failed,
                    TotalRecords = (int)totalRecords,
                    ProcessedRecords = 0,
                    FailedRecords = failedCount,
                    ErrorMessage = LocalizedStrings.Get("ErrNoRecordsExported"),
                    StartedAt = startedAt,
                    CompletedAt = DateTime.UtcNow
                };
                MigrationJobMapper.ApplyResult(jobState, noDataResult);
                await jobRepository.SaveAsync(jobState);
                return noDataResult;
            }

            var excelProgress = new Progress<int>(current =>
            {
                progress?.Report(new ProgressInfo
                {
                    Stage = "Writing Excel",
                    Current = current,
                    Total = transformedData.Count,
                    StatusMessage = LocalizedStrings.Format("MsgWritingRow", current, transformedData.Count),
                    Elapsed = DateTime.UtcNow - startedAt
                });
            });

            string tempFilePath = Path.Combine(Path.GetTempPath(), $"migrix_{Guid.NewGuid():N}.xlsx");

            try
            {
                await using (var outStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    progress?.Report(new ProgressInfo
                    {
                        Stage = "Writing Excel",
                        Current = 0,
                        Total = transformedData.Count,
                        StatusMessage = LocalizedStrings.Get("MsgGeneratingExcel")
                    });

                    await populator.WriteAsync(outStream, targetColumns, transformedData,
                        rowProgress: excelProgress, ct: ct).ConfigureAwait(false);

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

    public async Task<BulkMigrationResult> ExecuteBulkExportAsync(
        ConnectionConfig connection,
        string outputDirectory,
        bool includeOptionalSources,
        IReadOnlyList<string>? sourceIds,
        IProgress<BulkProgressInfo>? progress,
        CancellationToken ct)
    {
        var startedAt = DateTime.UtcNow;
        var jobId = Guid.NewGuid();
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var bulkOutputDir = Path.Combine(outputDirectory, timestamp);
        Directory.CreateDirectory(bulkOutputDir);

        var sources = sourceIds is { Count: > 0 }
            ? [.. sourceRegistry.GetAllSources()
                .Where(s =>
                    sourceIds.Contains(s.SourceId, StringComparer.OrdinalIgnoreCase) ||
                    sourceIds.Contains(s.ViewName, StringComparer.OrdinalIgnoreCase) ||
                    sourceIds.Contains(s.ProfileName, StringComparer.OrdinalIgnoreCase))
                .OrderBy(s => s.ExportOrder)
                .ThenBy(s => s.ViewName, StringComparer.OrdinalIgnoreCase)]
            : sourceRegistry.GetSourcesForBulkExport(includeOptionalSources);

        var requiredTables = sources
            .Select(s => s.SourceTable)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var existingTables = (await extractor.GetExistingTableNamesAsync(connection, requiredTables!, ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var items = new List<BulkExportItemResult>();
        var index = 0;

        foreach (var source in sources)
        {
            ct.ThrowIfCancellationRequested();
            index++;

            progress?.Report(new BulkProgressInfo
            {
                CurrentIndex = index,
                TotalSources = sources.Count,
                ProfileName = source.ProfileName,
                ViewName = source.ViewName,
                Stage = "Starting",
                StatusMessage = $"Processing {source.ProfileName}..."
            });

            if (string.IsNullOrWhiteSpace(source.SourceTable) ||
                !existingTables.Contains(source.SourceTable))
            {
                items.Add(new BulkExportItemResult
                {
                    ProfileName = source.ProfileName,
                    ViewName = source.ViewName,
                    Status = MigrationStatus.Failed,
                    ErrorMessage = string.IsNullOrWhiteSpace(source.SourceTable)
                        ? LocalizedStrings.Get("ErrSourceTableNotConfigured")
                        : string.Format(LocalizedStrings.Get("ErrLegacyTableNotFound"), source.SourceTable)
                });
                continue;
            }

            try
            {
                var request = new MigrationRequest
                {
                    JobName = $"Bulk: {source.ProfileName}",
                    ConnectionConfig = connection,
                    LegacyTableName = source.ViewName,
                    ErpEntityName = source.ErpEntityName,
                    TemplateId = source.TemplateId,
                    ExportMode = ExportMode.LocalFile,
                    OutputDirectory = bulkOutputDir
                };

                var seedConfig = mappingConfig.GetBundledConfigForLegacyTable(source.ViewName);
                if (seedConfig?.FieldMappings is { Count: > 0 })
                    request.InlineFieldMappings = [.. seedConfig.FieldMappings];

                var singleProgress = new Progress<ProgressInfo>(p =>
                {
                    progress?.Report(new BulkProgressInfo
                    {
                        CurrentIndex = index,
                        TotalSources = sources.Count,
                        ProfileName = source.ProfileName,
                        ViewName = source.ViewName,
                        Stage = p.Stage,
                        StatusMessage = p.StatusMessage
                    });
                });

                var result = await ExecuteMigrationAsync(request, singleProgress, ct);

                items.Add(new BulkExportItemResult
                {
                    ProfileName = source.ProfileName,
                    ViewName = source.ViewName,
                    FilePath = result.OutputFilePath,
                    Status = result.Status,
                    RecordCount = result.ProcessedRecords,
                    ErrorMessage = result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                logger.LogError($"Bulk export failed for {source.ViewName}: {ex.Message}", nameof(MigrationEngine));
                items.Add(new BulkExportItemResult
                {
                    ProfileName = source.ProfileName,
                    ViewName = source.ViewName,
                    Status = MigrationStatus.Failed,
                    ErrorMessage = ex.Message
                });
            }
        }

        var succeeded = items.Count(i => i.Status == MigrationStatus.Completed);
        var failed = items.Count(i => i.Status == MigrationStatus.Failed);

        await WriteBulkReportAsync(bulkOutputDir, items, ct);

        return new BulkMigrationResult
        {
            JobId = jobId,
            Status = failed == 0
                ? MigrationStatus.Completed
                : succeeded > 0
                    ? MigrationStatus.PartiallyCompleted
                    : MigrationStatus.Failed,
            OutputDirectory = bulkOutputDir,
            SucceededCount = succeeded,
            FailedCount = failed,
            StartedAt = startedAt,
            CompletedAt = DateTime.UtcNow,
            Items = items
        };
    }

    private static async Task WriteBulkReportAsync(
        string outputDirectory,
        IReadOnlyList<BulkExportItemResult> items,
        CancellationToken ct)
    {
        var reportPath = Path.Combine(outputDirectory, "bulk-export-report.json");
        var json = JsonSerializer.Serialize(items, MigrixJsonOptions.Default);
        await File.WriteAllTextAsync(reportPath, json, ct);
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
        [.. profile.MappingRules.Select(r => new FieldMappingDto
        {
            SourceField = r.SourceField,
            TargetField = r.TargetField,
            DataType = r.DataType.ToString(),
            DefaultValue = r.DefaultValue,
            IsRequired = r.IsRequired,
            OrdinalPosition = r.OrdinalPosition
        })];

    private static IReadOnlyList<string> GetTargetColumns(MigrationSourceDto? source, MappingProfile profile) =>
        source?.TargetColumns.Count > 0
            ? source.TargetColumns
            : [.. profile.MappingRules.OrderBy(r => r.OrdinalPosition).Select(r => r.TargetField)];

    private async Task<MappingProfile> LoadMappingProfileAsync(MigrationRequest request,
        IReadOnlyList<Dictionary<string, object>> sampleData)
    {
        if (request.InlineFieldMappings is { Count: > 0 })
            return BuildProfileFromInlineMappings(request);

        if (request.MappingProfileId.HasValue)
            return await mappingConfig.GetProfileByIdAsync(request.MappingProfileId.Value);

        var bundled = mappingConfig.GetBundledConfigForLegacyTable(request.LegacyTableName);
        if (bundled != null)
            return BundledMappingSeedLoader.CreateProfile(bundled);

        var profiles = await mappingConfig.GetProfilesAsync();
        var byTable = profiles.FirstOrDefault(p =>
            p.LegacyTableName.Equals(request.LegacyTableName, StringComparison.OrdinalIgnoreCase));
        if (byTable != null)
            return byTable;

        var sourceFields = sampleData.Count > 0
            ? sampleData[0].Keys.ToList()
            : [];
        return await mappingConfig.AutoGenerateProfileAsync(
            sourceFields, request.LegacyTableName, request.ErpEntityName, request.TemplateId ?? string.Empty);
    }

    private static MappingProfile BuildProfileFromInlineMappings(MigrationRequest request)
    {
        var profile = new MappingProfile(
            $"Session-{request.LegacyTableName}",
            request.LegacyTableName,
            request.ErpEntityName,
            request.TemplateId ?? string.Empty)
        {
            Description = "Wizard session mapping"
        };

        foreach (var field in request.InlineFieldMappings!.OrderBy(f => f.OrdinalPosition))
        {
            Enum.TryParse<MappingDataType>(field.DataType, ignoreCase: true, out var dataType);
            profile.AddRule(new MappingRule(
                field.SourceField,
                field.TargetField,
                dataType,
                field.OrdinalPosition,
                field.DefaultValue,
                field.IsRequired,
                field.TransformationExpression));
        }

        return profile;
    }

    private static List<Dictionary<string, object>> FilterValidExportRows(
        IReadOnlyList<Dictionary<string, object>> rows,
        IReadOnlyList<ValidationResult> validationResults)
    {
        var invalidIndices = validationResults
            .SelectMany(r => r.Errors)
            .Where(e => e.RecordIndex.HasValue)
            .Select(e => e.RecordIndex!.Value)
            .ToHashSet();

        if (invalidIndices.Count == 0)
            return [.. rows];

        return [.. rows.Where((_, index) => !invalidIndices.Contains(index))];
    }
}
