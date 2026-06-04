namespace Migrix.Application.Interfaces;

public interface IFileExportService
{
    Task<string> SaveExcelFileAsync(byte[] fileData, string fileName,
        string? directory = null, CancellationToken ct = default);

    Task<string> SaveExcelFileAsync(Stream fileStream, string fileName,
        string? directory = null, CancellationToken ct = default);

    string GetDefaultExportDirectory();
    bool EnsureDirectoryExists(string directory);
}
