using ClosedXML.Excel;
using Migrix.Application.Interfaces;

namespace Migrix.Infrastructure.ExcelProcessing;

public sealed class ExcelPopulator(IMigrationLogger logger) : IExcelPopulator
{
    private const int BatchSize = 500;
    private readonly IMigrationLogger _logger = logger;

    public async Task<byte[]> PopulateTemplateAsync(byte[] templateData,
        IReadOnlyList<Dictionary<string, object>> data,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default)
    {
        await using var ms = new MemoryStream();
        await PopulateTemplateAsync(ms, new MemoryStream(templateData), data, sheetName, rowProgress, ct);
        ms.Position = 0;
        return ms.ToArray();
    }

    public async Task<byte[]> GenerateExcelFromScratchAsync(
        IReadOnlyList<Dictionary<string, object>> data,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default)
    {
        await using var ms = new MemoryStream();
        await GenerateExcelFromScratchAsync(ms, data, sheetName, rowProgress, ct);
        ms.Position = 0;
        return ms.ToArray();
    }

    public async Task PopulateTemplateAsync(Stream outputStream, Stream templateStream,
        IReadOnlyList<Dictionary<string, object>> data,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            using var workbook = new XLWorkbook(templateStream);

            var dataSheet = workbook.Worksheets.FirstOrDefault(w =>
                w.Name.Equals(sheetName, StringComparison.OrdinalIgnoreCase))
                ?? workbook.Worksheets.Add(sheetName);

            var existingSheetName = dataSheet.Name;
            ClearDataSheet(dataSheet);
            PopulateHeaderRow(dataSheet, data);
            PopulateDataRows(dataSheet, data, rowProgress, ct);

            _logger.LogDebug($"Populated template '{existingSheetName}' with {data.Count} rows.");

            workbook.SaveAs(outputStream);
        }, ct).ConfigureAwait(false);

        if (outputStream.CanSeek)
            outputStream.Position = 0;
    }

    public async Task GenerateExcelFromScratchAsync(Stream outputStream,
        IReadOnlyList<Dictionary<string, object>> data,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add(sheetName);

            PopulateHeaderRow(sheet, data);
            PopulateDataRows(sheet, data, rowProgress, ct);

            _logger.LogDebug($"Generated Excel from scratch with {data.Count} rows.");

            workbook.SaveAs(outputStream);
        }, ct).ConfigureAwait(false);

        if (outputStream.CanSeek)
            outputStream.Position = 0;
    }

    private static void ClearDataSheet(IXLWorksheet sheet)
    {
        if (sheet.LastCellUsed() != null)
        {
            sheet.Range(sheet.FirstCellUsed().Address, sheet.LastCellUsed().Address).Clear();
        }
    }

    private static void PopulateHeaderRow(IXLWorksheet sheet,
        IReadOnlyList<Dictionary<string, object>> data)
    {
        if (data.Count == 0) return;

        var headers = data[0].Keys.ToList();
        for (int col = 0; col < headers.Count; col++)
        {
            var cell = sheet.Cell(1, col + 1);
            cell.Value = headers[col];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
        }
    }

    private static void PopulateDataRows(IXLWorksheet sheet,
        IReadOnlyList<Dictionary<string, object>> data,
        IProgress<int>? rowProgress, CancellationToken ct)
    {
        if (data.Count == 0) return;

        var headers = data[0].Keys.ToList();
        int currentRow = 2;

        for (int i = 0; i < data.Count; i++)
        {
            ct.ThrowIfCancellationRequested();

            for (int col = 0; col < headers.Count; col++)
            {
                var cell = sheet.Cell(currentRow, col + 1);
                var value = data[i][headers[col]];
                SetCellValue(cell, value);
            }

            if ((i + 1) % BatchSize == 0)
                sheet.Columns().AdjustToContents();

            currentRow++;
            rowProgress?.Report(i + 1);
        }

        sheet.Columns().AdjustToContents();
    }

    public static async Task<byte[]> ToByteArrayAsync(Stream stream)
    {
        if (stream is MemoryStream ms)
            return ms.ToArray();

        await using var temp = new MemoryStream();
        if (stream.CanSeek)
            stream.Position = 0;

        await stream.CopyToAsync(temp);
        return temp.ToArray();
    }

    private static void SetCellValue(IXLCell cell, object value)
    {
        if (value == null)
        {
            cell.Value = string.Empty;
            return;
        }

        switch (value)
        {
            case int intVal:
                cell.Value = intVal;
                break;
            case long longVal:
                cell.Value = longVal;
                break;
            case decimal decVal:
                cell.Value = decVal;
                break;
            case double dblVal:
                cell.Value = dblVal;
                break;
            case float fltVal:
                cell.Value = fltVal;
                break;
            case DateTime dtVal:
                cell.Value = dtVal;
                cell.Style.NumberFormat.Format = "yyyy-MM-dd HH:mm:ss";
                break;
            case bool boolVal:
                cell.Value = boolVal;
                break;
            case Guid guidVal:
                cell.Value = guidVal.ToString();
                break;
            default:
                cell.Value = value.ToString();
                break;
        }
    }
}
