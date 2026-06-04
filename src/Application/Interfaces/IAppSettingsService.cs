using Migrix.Application.DTOs;

namespace Migrix.Application.Interfaces;

public interface IAppSettingsService
{
    AppSettingsDto Current { get; }
    Task LoadAsync();
    Task SaveAsync();
}
