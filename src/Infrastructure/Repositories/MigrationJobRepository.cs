using System.Text.Json;
using Migrix.Application.Interfaces;
using Migrix.Domain.Entities;

namespace Migrix.Infrastructure.Repositories;

public sealed class MigrationJobRepository : IMigrationJobRepository
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly List<MigrationJob> _jobs = [];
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

    public Task<MigrationJob> GetByIdAsync(Guid id)
    {
        lock (_lock)
        {
            var job = _jobs.FirstOrDefault(j => j.Id == id);
            return Task.FromResult(job!);
        }
    }

    public Task<IReadOnlyList<MigrationJob>> GetAllAsync()
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<MigrationJob>>([.. _jobs]);
        }
    }

    public Task AddAsync(MigrationJob job)
    {
        lock (_lock)
        {
            _jobs.Add(job);
            SaveToDisk(job);
        }
        return Task.CompletedTask;
    }

    public Task UpdateAsync(MigrationJob job)
    {
        lock (_lock)
        {
            var index = _jobs.FindIndex(j => j.Id == job.Id);
            if (index >= 0)
            {
                _jobs[index] = job;
                SaveToDisk(job);
            }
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

    public Task<IReadOnlyList<MigrationJob>> GetRecentAsync(int count = 20)
    {
        lock (_lock)
        {
            var recent = _jobs.OrderByDescending(j => j.CreatedAt).Take(count).ToList();
            return Task.FromResult<IReadOnlyList<MigrationJob>>(recent);
        }
    }

    private void SaveToDisk(MigrationJob job)
    {
        try
        {
            var filePath = GetJobFilePath(job.Id);
            var json = JsonSerializer.Serialize(job, WriteOptions);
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
                    var job = JsonSerializer.Deserialize<MigrationJob>(json, ReadOptions);
                    if (job != null)
                        _jobs.Add(job);
                }
                catch { }
            }
        }
        catch { }
    }

    private string GetJobFilePath(Guid jobId) =>
        Path.Combine(_persistencePath, $"job_{jobId:N}.json");
}
