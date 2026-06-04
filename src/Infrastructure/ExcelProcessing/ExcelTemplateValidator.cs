using ClosedXML.Excel;
using Migrix.Application.DTOs;

namespace Migrix.Infrastructure.ExcelProcessing;

public sealed class ExcelTemplateValidator
{
    public IReadOnlyList<string> Validate(byte[] templateData, TemplateInfoDto templateInfo)
    {
        var errors = new List<string>();

        try
        {
            using var stream = new MemoryStream(templateData);
            using var workbook = new XLWorkbook(stream);

            var instructionsSheet = workbook.Worksheets.FirstOrDefault(w =>
                w.Name.Equals("Instructions", StringComparison.OrdinalIgnoreCase));
            if (instructionsSheet == null)
                errors.Add("Missing required 'Instructions' sheet.");

            var dataSheet = workbook.Worksheets.FirstOrDefault(w =>
                w.Name.Equals("Data", StringComparison.OrdinalIgnoreCase));
            if (dataSheet == null)
            {
                errors.Add("Missing required 'Data' sheet.");
            }
            else
            {
                var firstRowCells = dataSheet.Row(1).CellsUsed().ToList();
                var templateFieldNames = templateInfo.Fields.Select(f => f.Name).ToList();

                foreach (var field in templateFieldNames)
                {
                    if (!firstRowCells.Any(c =>
                        c.GetString().Equals(field, StringComparison.OrdinalIgnoreCase)))
                    {
                        errors.Add($"Expected field '{field}' not found in Data sheet header.");
                    }
                }
            }

            if (instructionsSheet != null)
            {
                var ws = workbook.Worksheet("Instructions");
                try { var _ = ws.IsProtected; } catch { }
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Invalid Excel file: {ex.Message}");
        }

        return errors;
    }
}
