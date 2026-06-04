namespace Migrix.Application.Interfaces;

public interface IExcelPopulator
{
    Task<byte[]> PopulateTemplateAsync(byte[] templateData,
        IReadOnlyList<Dictionary<string, object>> data,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default);

    Task<byte[]> GenerateExcelFromScratchAsync(
        IReadOnlyList<Dictionary<string, object>> data,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default);

    // Stream-based APIs to avoid loading entire file into memory
    Task PopulateTemplateAsync(Stream outputStream, Stream templateStream,
        IReadOnlyList<Dictionary<string, object>> data,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default);

    Task GenerateExcelFromScratchAsync(Stream outputStream,
        IReadOnlyList<Dictionary<string, object>> data,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default);
}
