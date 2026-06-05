using ClosedXML.Excel;
using Migrix.Application.Interfaces;

namespace Migrix.Infrastructure.ExcelProcessing;

public sealed class ExcelPopulator(IMigrationLogger logger) : IExcelPopulator
{
    private const int BatchSize = 500;

    public async Task<byte[]> WriteAsync(
        IReadOnlyList<string> columnHeaders,
        IReadOnlyList<Dictionary<string, object>> rows,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default)
    {
        await using var ms = new MemoryStream();
        await WriteAsync(ms, columnHeaders, rows, sheetName, rowProgress, ct);
        ms.Position = 0;
        return ms.ToArray();
    }

    public async Task WriteAsync(Stream outputStream,
        IReadOnlyList<string> columnHeaders,
        IReadOnlyList<Dictionary<string, object>> rows,
        string sheetName = "Data",
        IProgress<int>? rowProgress = null,
        CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add(sheetName);

            for (int col = 0; col < columnHeaders.Count; col++)
            {
                var cell = sheet.Cell(1, col + 1);
                cell.Value = columnHeaders[col];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            }

            int currentRow = 2;
            for (int i = 0; i < rows.Count; i++)
            {
                ct.ThrowIfCancellationRequested();

                for (int col = 0; col < columnHeaders.Count; col++)
                {
                    var header = columnHeaders[col];
                    var cell = sheet.Cell(currentRow, col + 1);
                    rows[i].TryGetValue(header, out var value);
                    SetCellValue(cell, value);
                }

                if ((i + 1) % BatchSize == 0)
                    sheet.Columns().AdjustToContents();

                currentRow++;
                rowProgress?.Report(i + 1);
            }

            sheet.Columns().AdjustToContents();
            logger.LogDebug($"Excel export wrote {rows.Count} row(s) with {columnHeaders.Count} column(s).");
            workbook.SaveAs(outputStream);
        }, ct).ConfigureAwait(false);

        if (outputStream.CanSeek)
            outputStream.Position = 0;
    }

    private static void SetCellValue(IXLCell cell, object? value)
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
