using Migrix.Application.Interfaces;

namespace Migrix.Infrastructure.FileExport;

public sealed class FileExportService(IMigrationLogger logger) : IFileExportService
{
    public async Task<string> SaveExcelFileAsync(byte[] fileData, string fileName,
        string? directory = null, CancellationToken ct = default)
    {
        var exportDir = directory ?? GetDefaultExportDirectory();
        EnsureDirectoryExists(exportDir);

        var filePath = Path.Combine(exportDir, SanitizeFileName(fileName));

        await File.WriteAllBytesAsync(filePath, fileData, ct);

        logger.LogInfo($"File saved: {filePath}");
        return filePath;
    }

    public async Task<string> SaveExcelFileAsync(Stream fileStream, string fileName,
        string? directory = null, CancellationToken ct = default)
    {
        var exportDir = directory ?? GetDefaultExportDirectory();
        EnsureDirectoryExists(exportDir);

        var filePath = Path.Combine(exportDir, SanitizeFileName(fileName));

        // Ensure stream at beginning if possible
        if (fileStream.CanSeek)
            fileStream.Position = 0;

        await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
        await fileStream.CopyToAsync(fs, ct);

        logger.LogInfo($"File saved: {filePath}");
        return filePath;
    }

    public string GetDefaultExportDirectory()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Migrix", "Exports");
    }

    public bool EnsureDirectoryExists(string directory)
    {
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
            return true;
        }
        return false;
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = string.Join("_", fileName.Split(invalidChars,
            StringSplitOptions.RemoveEmptyEntries));
        return sanitized.Length > 200 ? sanitized[..200] : sanitized;
    }
}
