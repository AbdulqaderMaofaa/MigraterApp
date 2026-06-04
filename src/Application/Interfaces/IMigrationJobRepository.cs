using Migrix.Domain.Entities;

namespace Migrix.Application.Interfaces;

public interface IMigrationJobRepository
{
    Task<MigrationJob> GetByIdAsync(Guid id);
    Task<IReadOnlyList<MigrationJob>> GetAllAsync();
    Task AddAsync(MigrationJob job);
    Task UpdateAsync(MigrationJob job);
    Task DeleteAsync(Guid id);
    Task<IReadOnlyList<MigrationJob>> GetRecentAsync(int count = 20);
}
