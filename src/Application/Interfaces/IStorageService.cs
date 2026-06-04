namespace Migrix.Application.Interfaces;

public interface IStorageService
{
    string BasePath { get; }
    string ProfilesPath { get; }
    string HistoryPath { get; }
    string ConnectionsPath { get; }
    string SettingsPath { get; }
    string TemplatesPath { get; }
    string LogsPath { get; }
    string BackupsPath { get; }
    bool IsDefaultLocation { get; }
    long TotalSizeBytes { get; }

    Task InitializeAsync();
    Task ChangeLocationAsync(string newPath);
    Task ResetToDefaultAsync();
    Task OpenInExplorerAsync();

    Task CreateBackupAsync(string outputPath);
    Task RestoreBackupAsync(string backupPath);

    Task<string> GetStorageSummaryAsync();
    Task<int> GetProfileCountAsync();
    Task<int> GetConnectionCountAsync();
    Task<int> GetHistoryCountAsync();
    Task<int> GetTemplateCountAsync();

    string EncryptString(string plainText);
    string DecryptString(string cipherText);
}
