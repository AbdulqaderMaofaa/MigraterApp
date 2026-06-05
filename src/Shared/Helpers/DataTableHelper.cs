using System.Data;

namespace Migrix.Shared.Helpers;

public static class DataTableHelper
{
    public static DataTable ToDataTable(IReadOnlyList<Dictionary<string, object>> data)
    {
        var table = new DataTable();
        if (data.Count == 0)
            return table;

        foreach (var key in data[0].Keys)
            table.Columns.Add(key, typeof(string));

        foreach (var record in data)
        {
            var row = table.NewRow();
            foreach (var kv in record)
                row[kv.Key] = kv.Value?.ToString() ?? string.Empty;
            table.Rows.Add(row);
        }

        return table;
    }
}
