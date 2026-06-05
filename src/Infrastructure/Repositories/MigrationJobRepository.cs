using System.Text.Json;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Shared.Json;
using Migrix.Shared.Localization;

namespace Migrix.Infrastructure.Repositories;

public sealed class MigrationJobRepository : IMigrationJobRepository
{
    private readonly List<MigrationJobState> _jobs = [];
    private readonly string _persistencePath;
    private readonly object _lock = new();

    public MigrationJobRepository(IStorageService? storage = null)
    {
        _persistencePath = storage != null
            ? Path.Combine(storage.BasePath, "Jobs")
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Migrix", "Jobs");
        Directory.CreateDirectory(_persistencePath);
        LoadFromDisk();
    }

    public Task<MigrationJobState> GetByIdAsync(Guid id)
    {
        lock (_lock)
        {
            var job = _jobs.FirstOrDefault(j => j.Id == id)
                ?? throw new KeyNotFoundException(LocalizedStrings.Format("ErrMigrationJobNotFound", id));
            return Task.FromResult(job);
        }
    }

    public Task<IReadOnlyList<MigrationJobState>> GetAllAsync()
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<MigrationJobState>>([.. _jobs]);
        }
    }

    public Task SaveAsync(MigrationJobState job)
    {
        lock (_lock)
        {
            var index = _jobs.FindIndex(j => j.Id == job.Id);
            if (index >= 0)
                _jobs[index] = job;
            else
                _jobs.Add(job);
            SaveToDisk(job);
        }
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        lock (_lock)
        {
            _jobs.RemoveAll(j => j.Id == id);
            var filePath = GetJobFilePath(id);
            if (File.Exists(filePath))
                File.Delete(filePath);
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<MigrationJobState>> GetRecentAsync(int count = 20)
    {
        lock (_lock)
        {
            var recent = _jobs.OrderByDescending(j => j.CreatedAt).Take(count).ToList();
            return Task.FromResult<IReadOnlyList<MigrationJobState>>(recent);
        }
    }

    public Task<MigrationJobState?> GetLatestResumableAsync()
    {
        lock (_lock)
        {
            var job = _jobs
                .Where(j => j.Status is MigrationStatus.Pending
                    or MigrationStatus.Cancelled
                    or MigrationStatus.Failed
                    or MigrationStatus.Extracting
                    or MigrationStatus.Transforming)
                .OrderByDescending(j => j.CreatedAt)
                .FirstOrDefault();
            return Task.FromResult(job);
        }
    }

    private void SaveToDisk(MigrationJobState job)
    {
        try
        {
            var filePath = GetJobFilePath(job.Id);
            var json = JsonSerializer.Serialize(job, MigrixJsonOptions.Default);
            File.WriteAllText(filePath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to persist job: {ex.Message}");
        }
    }

    private void LoadFromDisk()
    {
        try
        {
            if (!Directory.Exists(_persistencePath)) return;

            foreach (var file in Directory.GetFiles(_persistencePath, "*.json"))
            {
                try
                {
                    var json = File.ReadAllText(file);
                    var job = JsonSerializer.Deserialize<MigrationJobState>(json, MigrixJsonOptions.Default);
                    if (job != null)
                        _jobs.Add(job);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to load job file '{file}': {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load jobs: {ex.Message}");
        }
    }

    private string GetJobFilePath(Guid jobId) =>
        Path.Combine(_persistencePath, $"job_{jobId:N}.json");
}
