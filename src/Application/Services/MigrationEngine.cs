using System.IO;
using System.Linq;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Entities;
using Migrix.Domain.Enums;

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
    IMigrationLogger logger) : IMigrationEngine
{
    public async Task<MigrationResult> PreviewMigrationAsync(MigrationRequest request,
        CancellationToken ct = default)
    {
        logger.LogInfo($"Preview migration started for table: {request.LegacyTableName}");

        try
        {
            var data = await extractor.ExtractDataAsync(
                request.ConnectionConfig,
                request.LegacyTableName,
                maxRecords: 10,
                ct: ct);

            var profile = await LoadMappingProfileAsync(request, data);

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
        var startedAt = DateTime.UtcNow;
        logger.LogInfo($"Migration '{request.JobName}' started.");

        try
        {
            progress?.Report(new ProgressInfo
            {
                Stage = "Extracting", Current = 0, Total = 1,
                StatusMessage = $"Connecting to legacy database {request.ConnectionConfig.Server}..."
            });

            var recordCount = await extractor.GetRecordCountAsync(
                request.ConnectionConfig, request.LegacyTableName, ct);

            var totalRecords = request.MaxRecords.HasValue
                ? Math.Min(recordCount, request.MaxRecords.Value)
                : recordCount;

            logger.LogInfo($"Extracting {totalRecords} records from {request.LegacyTableName}");

            var extractProgress = new Progress<int>(current =>
            {
                progress?.Report(new ProgressInfo
                {
                    Stage = "Extracting",
                    Current = current,
                    Total = (int)totalRecords,
                    StatusMessage = $"Extracting record {current} of {totalRecords}...",
                    Elapsed = DateTime.UtcNow - startedAt
                });
            });

            var rawData = await extractor.ExtractDataAsync(
                request.ConnectionConfig,
                request.LegacyTableName,
                maxRecords: request.MaxRecords,
                recordProgress: extractProgress,
                ct: ct);

            logger.LogInfo($"Extracted {rawData.Count} records.");

            progress?.Report(new ProgressInfo
            {
                Stage = "Validating",
                Current = 0,
                Total = rawData.Count,
                StatusMessage = "Validating extracted data..."
            });

            progress?.Report(new ProgressInfo
            {
                Stage = "Transforming",
                Current = 0,
                Total = rawData.Count,
                StatusMessage = "Loading mapping profile..."
            });

            var profile = await LoadMappingProfileAsync(request, rawData);

            logger.LogInfo($"Mapping profile '{profile.Name}' loaded with {profile.MappingRules.Count} rules.");

            int failedCount = 0;
            var fieldMappings = profile.MappingRules.Select(r => new FieldMappingDto
            {
                SourceField = r.SourceField,
                TargetField = r.TargetField,
                DataType = r.DataType.ToString(),
                DefaultValue = r.DefaultValue,
                IsRequired = r.IsRequired,
                OrdinalPosition = r.OrdinalPosition
            }).ToList();

            progress?.Report(new ProgressInfo
            {
                Stage = "Validating",
                Current = 0,
                Total = rawData.Count,
                StatusMessage = "Validating data..."
            });

            var validationResults = validator.ValidateDataset(rawData, fieldMappings);
            int totalErrors = validationResults.Sum(r => r.ErrorCount);
            int totalWarnings = validationResults.Sum(r => r.WarningCount);
            if (totalErrors > 0 || totalWarnings > 0)
            {
                logger.LogWarning($"Validation found {totalErrors} errors and {totalWarnings} warnings.");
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

            var transformedData = transformer.Transform(rawData, profile);

            logger.LogInfo($"Transformed {transformedData.Count} records.");

            var excelProgress = new Progress<int>(current =>
            {
                progress?.Report(new ProgressInfo
                {
                    Stage = "Populating Excel",
                    Current = current,
                    Total = transformedData.Count,
                    StatusMessage = $"Writing row {current} of {transformedData.Count}...",
                    Elapsed = DateTime.UtcNow - startedAt
                });
            });

            bool useTemplate = !string.IsNullOrWhiteSpace(request.TemplateId);

            string tempFilePath = Path.Combine(Path.GetTempPath(), $"migrix_{Guid.NewGuid():N}.xlsx");

            try
            {
                // Populate Excel directly to a temp file stream
                await using (var outStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    if (useTemplate)
                    {
                        progress?.Report(new ProgressInfo
                        {
                            Stage = "Populating Excel",
                            Current = 0,
                            Total = 1,
                            StatusMessage = $"Downloading template '{request.TemplateId}'..."
                        });

                        var templateData = await templateService.DownloadTemplateAsync(request.TemplateId!, ct);
                        logger.LogInfo($"Template '{request.TemplateId}' downloaded ({templateData.Length} bytes).");

                        await populator.PopulateTemplateAsync(outStream, new MemoryStream(templateData), transformedData,
                            rowProgress: excelProgress, ct: ct).ConfigureAwait(false);
                    }
                    else
                    {
                        progress?.Report(new ProgressInfo
                        {
                            Stage = "Populating Excel",
                            Current = 0,
                            Total = 1,
                            StatusMessage = "Generating Excel from scratch..."
                        });

                        await populator.GenerateExcelFromScratchAsync(outStream, transformedData,
                            rowProgress: excelProgress, ct: ct).ConfigureAwait(false);

                        logger.LogInfo("Excel file generated from scratch (no template).");
                    }

                    // ensure data flushed
                    await outStream.FlushAsync(ct).ConfigureAwait(false);
                    if (outStream.CanSeek)
                        outStream.Position = 0;
                }

                logger.LogInfo($"Excel file populated with {transformedData.Count} records.");

                string? localPath = null;
                bool uploaded = false;

                if (request.ExportMode == ExportMode.LocalFile || request.ExportMode == ExportMode.Both)
                {
                    progress?.Report(new ProgressInfo
                    {
                        Stage = "Exporting",
                        Current = 1,
                        Total = 1,
                        StatusMessage = "Saving Excel file locally..."
                    });

                    var fileName = $"{request.ErpEntityName}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                    await using (var readStream = new FileStream(tempFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        localPath = await fileExport.SaveExcelFileAsync(readStream, fileName, request.OutputDirectory, ct).ConfigureAwait(false);
                    }

                    logger.LogInfo($"File saved: {localPath}");
                }

                if (request.ExportMode == ExportMode.ApiUpload || request.ExportMode == ExportMode.Both)
                {
                    progress?.Report(new ProgressInfo
                    {
                        Stage = "Uploading",
                        Current = 0,
                        Total = 1,
                        StatusMessage = "Uploading to ERP API..."
                    });

                    var uploadProgress = new Progress<double>(pct =>
                    {
                        var clamped = Math.Max(0.0, Math.Min(100.0, pct));
                        progress?.Report(new ProgressInfo
                        {
                            Stage = "Uploading",
                            Current = (int)clamped,
                            Total = 100,
                            StatusMessage = $"Uploading: {clamped:F0}%..."
                        });
                    });

                    var fileName = $"{request.ErpEntityName}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    await using (var readStream = new FileStream(tempFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        uploaded = await apiUpload.UploadFileAsync(readStream, fileName, request.TemplateId ?? string.Empty, uploadProgress, ct).ConfigureAwait(false);
                    }

                    logger.LogInfo(uploaded ? "File uploaded successfully." : "File upload failed.");
                }

                var result = new MigrationResult
                {
                    JobId = Guid.NewGuid(),
                    JobName = request.JobName,
                    Status = MigrationStatus.Completed,
                    TotalRecords = rawData.Count,
                    ProcessedRecords = transformedData.Count,
                    FailedRecords = failedCount,
                    OutputFilePath = localPath,
                    FileUploaded = uploaded,
                    StartedAt = startedAt,
                    CompletedAt = DateTime.UtcNow
                };

                progress?.Report(new ProgressInfo
                {
                    Stage = "Completed",
                    Current = 1,
                    Total = 1,
                    StatusMessage = "Migration completed successfully."
                });

                logger.LogInfo($"Migration '{request.JobName}' completed successfully.");
                return result;
            }
            finally
            {
                try { if (File.Exists(tempFilePath)) File.Delete(tempFilePath); } catch { }
            }
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Migration was cancelled by user.");
            return new MigrationResult
            {
                JobId = Guid.NewGuid(),
                JobName = request.JobName,
                Status = MigrationStatus.Cancelled,
                StartedAt = startedAt,
                CompletedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            logger.LogError($"Migration failed: {ex.Message}", nameof(MigrationEngine), ex.ToString());
            return new MigrationResult
            {
                JobId = Guid.NewGuid(),
                JobName = request.JobName,
                Status = MigrationStatus.Failed,
                ErrorMessage = ex.Message,
                StartedAt = startedAt,
                CompletedAt = DateTime.UtcNow
            };
        }
    }

    private async Task<MappingProfile> LoadMappingProfileAsync(MigrationRequest request,
        IReadOnlyList<Dictionary<string, object>> sampleData)
    {
        if (request.MappingProfileId.HasValue)
        {
            _ = sampleData;
            return await mappingConfig.GetProfileByIdAsync(request.MappingProfileId.Value);
        }

        var sourceFields = sampleData.Count > 0
            ? sampleData[0].Keys.ToList()
            : [];
        var profile = await mappingConfig.AutoGenerateProfileAsync(
            sourceFields, request.LegacyTableName, request.ErpEntityName, request.TemplateId!);
        return profile;
    }
}
