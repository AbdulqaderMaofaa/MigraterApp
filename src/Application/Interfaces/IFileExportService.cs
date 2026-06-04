namespace Migrix.Application.Interfaces;

public interface IFileExportService
{
    Task<string> SaveExcelFileAsync(byte[] fileData, string fileName,
        string? directory = null, CancellationToken ct = default);
    string GetDefaultExportDirectory();
    bool EnsureDirectoryExists(string directory);
}
