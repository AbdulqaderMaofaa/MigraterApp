using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Migrix.Application.Interfaces;
using Migrix.Shared.Json;
using Migrix.Shared.Localization;

namespace Migrix.Infrastructure.Storage;

public sealed class StorageService : IStorageService
{
    private string _basePath;
    private const string ConfigFileName = "storage_config.json";
    private const string DefaultLocationMarker = ".default";

    public string BasePath => _basePath;
    public string ProfilesPath => Path.Combine(_basePath, "Profiles");
    public string HistoryPath => Path.Combine(_basePath, "History");
    public string ConnectionsPath => Path.Combine(_basePath, "Connections");
    public string SettingsPath => Path.Combine(_basePath, "Settings");
    public string TemplatesPath => Path.Combine(_basePath, "Templates");
    public string LogsPath => Path.Combine(_basePath, "Logs");
    public string BackupsPath => Path.Combine(_basePath, "Backups");
    public bool IsDefaultLocation { get; private set; }
    public long TotalSizeBytes { get; private set; }

    public StorageService()
    {
        _basePath = GetDefaultBasePath();
        IsDefaultLocation = true;
    }

    public async Task InitializeAsync()
    {
        var configPath = GetConfigPath();
        if (File.Exists(configPath))
        {
            try
            {
                var json = await File.ReadAllTextAsync(configPath);
                var config = JsonSerializer.Deserialize<StorageConfig>(json, MigrixJsonOptions.Default);
                if (config != null && !string.IsNullOrWhiteSpace(config.CustomPath)
                    && Directory.Exists(config.CustomPath))
                {
                    _basePath = config.CustomPath;
                    IsDefaultLocation = false;
                }
            }
            catch { }
        }

        EnsureDirectoriesExist();
        await CalculateSizeAsync();
    }

    public async Task ChangeLocationAsync(string newPath)
    {
        if (string.IsNullOrWhiteSpace(newPath))
            throw new ArgumentException(LocalizedStrings.Get("ErrPathEmpty"));

        var fullPath = Path.GetFullPath(newPath);

        if (!Directory.Exists(fullPath))
            Directory.CreateDirectory(fullPath);

        var testFile = Path.Combine(fullPath, ".write_test");
        try
        {
            await File.WriteAllTextAsync(testFile, "test");
            File.Delete(testFile);
        }
        catch
        {
            throw new UnauthorizedAccessException(
                LocalizedStrings.Format("ErrCannotWriteToPath", fullPath));
        }

        var oldPath = _basePath;
        var newFullPath = fullPath;

        if (Directory.Exists(oldPath))
        {
            foreach (var dir in Directory.GetDirectories(oldPath))
            {
                var dirName = Path.GetFileName(dir);
                var target = Path.Combine(newFullPath, dirName);
                if (Directory.Exists(target))
                    Directory.Delete(target, recursive: true);
                Directory.Move(dir, target);
            }

            foreach (var file in Directory.GetFiles(oldPath))
            {
                var fileName = Path.GetFileName(file);
                if (fileName == ConfigFileName) continue;
                var target = Path.Combine(newFullPath, fileName);
                if (File.Exists(target)) File.Delete(target);
                File.Move(file, target);
            }
        }

        _basePath = newFullPath;
        IsDefaultLocation = false;

        EnsureDirectoriesExist();

        var config = new StorageConfig { CustomPath = newFullPath };
        var configJson = JsonSerializer.Serialize(config, MigrixJsonOptions.Default);
        await File.WriteAllTextAsync(GetConfigPath(), configJson);

        await CalculateSizeAsync();
    }

    public async Task ResetToDefaultAsync()
    {
        var defaultPath = GetDefaultBasePath();

        if (_basePath != defaultPath && Directory.Exists(_basePath))
        {
            if (!Directory.Exists(defaultPath))
                Directory.CreateDirectory(defaultPath);

            foreach (var dir in Directory.GetDirectories(_basePath))
            {
                var dirName = Path.GetFileName(dir);
                var target = Path.Combine(defaultPath, dirName);
                if (Directory.Exists(target))
                    Directory.Delete(target, recursive: true);
                Directory.Move(dir, target);
            }

            foreach (var file in Directory.GetFiles(_basePath))
            {
                var fileName = Path.GetFileName(file);
                if (fileName == ConfigFileName) continue;
                var target = Path.Combine(defaultPath, fileName);
                if (File.Exists(target)) File.Delete(target);
                File.Move(file, target);
            }
        }

        _basePath = defaultPath;
        IsDefaultLocation = true;

        EnsureDirectoriesExist();

        if (File.Exists(GetConfigPath()))
        {
            try { File.Delete(GetConfigPath()); } catch { }
        }

        await CalculateSizeAsync();
    }

    public Task OpenInExplorerAsync()
    {
        if (Directory.Exists(_basePath))
            System.Diagnostics.Process.Start("explorer.exe", _basePath);
        return Task.CompletedTask;
    }

    public Task CreateBackupAsync(string outputPath)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"Migrix_Backup_{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(tempDir);

            var dirs = new[] { "Profiles", "History", "Connections", "Settings", "Templates" };
            foreach (var dir in dirs)
            {
                var source = Path.Combine(_basePath, dir);
                var target = Path.Combine(tempDir, dir);
                if (Directory.Exists(source))
                    CopyDirectory(source, target);
            }

            if (File.Exists(outputPath))
                File.Delete(outputPath);

            ZipFile.CreateFromDirectory(tempDir, outputPath);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
        return Task.CompletedTask;
    }

    public Task RestoreBackupAsync(string backupPath)
    {
        if (!File.Exists(backupPath))
            throw new FileNotFoundException(LocalizedStrings.Get("ErrBackupNotFound"), backupPath);

        var tempDir = Path.Combine(Path.GetTempPath(), $"Migrix_Restore_{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(tempDir);
            ZipFile.ExtractToDirectory(backupPath, tempDir);
            ValidateExtractedPaths(tempDir);

            var dirs = new[] { "Profiles", "History", "Connections", "Settings", "Templates" };
            foreach (var dir in dirs)
            {
                var source = Path.Combine(tempDir, dir);
                var target = Path.Combine(_basePath, dir);
                if (Directory.Exists(source))
                {
                    if (Directory.Exists(target))
                        Directory.Delete(target, recursive: true);
                    Directory.Move(source, target);
                }
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
        return Task.CompletedTask;
    }

    public async Task<string> GetStorageSummaryAsync()
    {
        var profiles = await GetProfileCountAsync();
        var connections = await GetConnectionCountAsync();
        var history = await GetHistoryCountAsync();
        var templates = await GetTemplateCountAsync();

        return LocalizedStrings.Format("SsSummaryFormat", profiles, connections, history, templates,
            FormatSize(TotalSizeBytes));
    }

    public Task<int> GetProfileCountAsync()
    {
        return Task.FromResult(Directory.Exists(ProfilesPath)
            ? Directory.GetFiles(ProfilesPath, "*.json").Length : 0);
    }

    public Task<int> GetConnectionCountAsync()
    {
        if (!Directory.Exists(ConnectionsPath)) return Task.FromResult(0);
        var file = Path.Combine(ConnectionsPath, "saved_connections.json");
        if (!File.Exists(file)) return Task.FromResult(0);
        try
        {
            var json = File.ReadAllText(file);
            var list = JsonSerializer.Deserialize<List<object>>(json);
            return Task.FromResult(list?.Count ?? 0);
        }
        catch { return Task.FromResult(0); }
    }

    public Task<int> GetHistoryCountAsync()
    {
        return Task.FromResult(Directory.Exists(HistoryPath)
            ? Directory.GetFiles(HistoryPath, "*.json").Length : 0);
    }

    public Task<int> GetTemplateCountAsync()
    {
        return Task.FromResult(Directory.Exists(TemplatesPath)
            ? Directory.GetFiles(TemplatesPath, "*.*").Length : 0);
    }

    public string EncryptString(string plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return plainText;
        if (!OperatingSystem.IsWindows()) return plainText;
        try
        {
            var data = Encoding.UTF8.GetBytes(plainText);
            var encrypted = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(encrypted);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(LocalizedStrings.Get("ErrEncryptFailed"), ex);
        }
    }

    public string DecryptString(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText)) return cipherText;
        if (!OperatingSystem.IsWindows()) return cipherText;
        try
        {
            var data = Convert.FromBase64String(cipherText);
            var decrypted = ProtectedData.Unprotect(data, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(decrypted);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(LocalizedStrings.Get("ErrDecryptFailed"), ex);
        }
    }

    private static void ValidateExtractedPaths(string destinationDirectory)
    {
        var fullDestination = Path.GetFullPath(destinationDirectory);
        foreach (var file in Directory.EnumerateFiles(destinationDirectory, "*", SearchOption.AllDirectories))
        {
            var fullPath = Path.GetFullPath(file);
            if (!fullPath.StartsWith(fullDestination, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(LocalizedStrings.Get("ErrUnsafeBackupPaths"));
        }
    }

    private static string GetDefaultBasePath()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Migrix");
    }

    private string GetConfigPath()
    {
        var dir = Path.GetDirectoryName(GetDefaultBasePath());
        return Path.Combine(dir ?? _basePath, ConfigFileName);
    }

    private void EnsureDirectoriesExist()
    {
        foreach (var dir in new[]
        {
            _basePath, ProfilesPath, HistoryPath, ConnectionsPath,
            SettingsPath, TemplatesPath, LogsPath, BackupsPath
        })
        {
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);
        }
    }

    private async Task CalculateSizeAsync()
    {
        long size = 0;
        if (Directory.Exists(_basePath))
        {
            await Task.Run(() =>
            {
                foreach (var file in Directory.GetFiles(_basePath, "*.*", SearchOption.AllDirectories))
                {
                    try { size += new FileInfo(file).Length; } catch { }
                }
            });
        }
        TotalSizeBytes = size;
    }

    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var file in Directory.GetFiles(source))
        {
            var dest = Path.Combine(target, Path.GetFileName(file));
            File.Copy(file, dest, overwrite: true);
        }
        foreach (var dir in Directory.GetDirectories(source))
        {
            var dirName = Path.GetFileName(dir);
            CopyDirectory(dir, Path.Combine(target, dirName));
        }
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        return $"{bytes / (1024.0 * 1024.0):F1} MB";
    }

    private sealed record StorageConfig
    {
        public string? CustomPath { get; init; }
    }
}
