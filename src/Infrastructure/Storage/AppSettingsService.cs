using System.Text.Json;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;

namespace Migrix.Infrastructure.Storage;

public sealed class AppSettingsService(IStorageService storage) : IAppSettingsService
{
    private AppSettingsDto _current = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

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
            var loaded = JsonSerializer.Deserialize<AppSettingsDto>(json, JsonOptions);
            _current = loaded ?? new AppSettingsDto();

            if (!string.IsNullOrEmpty(_current.LastPasswordEncrypted))
                _current.LastPasswordEncrypted = storage.DecryptString(_current.LastPasswordEncrypted);
            if (!string.IsNullOrEmpty(_current.ErpPasswordEncrypted))
                _current.ErpPasswordEncrypted = storage.DecryptString(_current.ErpPasswordEncrypted);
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

            var json = JsonSerializer.Serialize(toSave, JsonOptions);
            await File.WriteAllTextAsync(FilePath, json);
        }
        catch
        {
            // Silently fail — settings save should never crash the app
        }
    }
}
