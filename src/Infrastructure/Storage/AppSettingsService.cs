using System.Text.Json;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Shared.Json;

namespace Migrix.Infrastructure.Storage;

public sealed class AppSettingsService(IStorageService storage, IErpApiConfiguration apiConfig) : IAppSettingsService
{
    private AppSettingsDto _current = new();

    private string FilePath => Path.Combine(storage.SettingsPath, "app_settings.json");

    public AppSettingsDto Current => _current;

    public async Task LoadAsync()
    {
        var path = FilePath;
        if (!File.Exists(path))
        {
            _current = new AppSettingsDto();
            return;
        }

        try
        {
            var json = await File.ReadAllTextAsync(path);
            var loaded = JsonSerializer.Deserialize<AppSettingsDto>(json, MigrixJsonOptions.Default);
            _current = loaded ?? new AppSettingsDto();

            if (!string.IsNullOrEmpty(_current.LastPasswordEncrypted))
                _current.LastPasswordEncrypted = storage.DecryptString(_current.LastPasswordEncrypted);
            if (!string.IsNullOrEmpty(_current.ErpPasswordEncrypted))
                _current.ErpPasswordEncrypted = storage.DecryptString(_current.ErpPasswordEncrypted);

            if (!string.IsNullOrWhiteSpace(_current.ErpApiBaseUrl))
                apiConfig.SetBaseUrl(_current.ErpApiBaseUrl);
        }
        catch
        {
            _current = new AppSettingsDto();
        }
    }

    public async Task SaveAsync()
    {
        try
        {
            var toSave = _current with { };

            if (!string.IsNullOrEmpty(toSave.LastPasswordEncrypted))
                toSave.LastPasswordEncrypted = storage.EncryptString(toSave.LastPasswordEncrypted);
            if (!string.IsNullOrEmpty(toSave.ErpPasswordEncrypted))
                toSave.ErpPasswordEncrypted = storage.EncryptString(toSave.ErpPasswordEncrypted);

            if (!string.IsNullOrWhiteSpace(toSave.ErpApiBaseUrl))
                apiConfig.SetBaseUrl(toSave.ErpApiBaseUrl);

            var json = JsonSerializer.Serialize(toSave, MigrixJsonOptions.Default);
            await File.WriteAllTextAsync(FilePath, json);
        }
        catch
        {
            // Silently fail — settings save should never crash the app
        }
    }
}
