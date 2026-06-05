namespace Migrix.Application.Interfaces;

public interface IExcelPopulator
{
    Task WriteAsync(Stream outputStream,
        IReadOnlyList<string> columnHeaders,
        IReadOnlyList<Dictionary<string, object>> rows,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default);

    Task<byte[]> WriteAsync(
        IReadOnlyList<string> columnHeaders,
        IReadOnlyList<Dictionary<string, object>> rows,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default);
}
