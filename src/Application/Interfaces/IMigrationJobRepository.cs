using Migrix.Application.DTOs;

namespace Migrix.Application.Interfaces;

public interface IMigrationJobRepository
{
    Task<MigrationJobState> GetByIdAsync(Guid id);
    Task<IReadOnlyList<MigrationJobState>> GetAllAsync();
    Task SaveAsync(MigrationJobState job);
    Task DeleteAsync(Guid id);
    Task<IReadOnlyList<MigrationJobState>> GetRecentAsync(int count = 20);
    Task<MigrationJobState?> GetLatestResumableAsync();
}
