using System.Data;

namespace Migrix.Shared.Helpers;

public static class DataTableHelper
{
    public static DataTable ToDataTable(IReadOnlyList<Dictionary<string, object>> records)
    {
        if (records == null || records.Count == 0)
            return new DataTable();

        var table = new DataTable();
        var columns = records[0].Keys.ToList();

        foreach (var col in columns)
            table.Columns.Add(col);

        foreach (var record in records)
        {
            var row = table.NewRow();
            foreach (var col in columns)
            {
                if (record.TryGetValue(col, out var value))
                    row[col] = value ?? DBNull.Value;
                else
                    row[col] = DBNull.Value;
            }
            table.Rows.Add(row);
        }

        return table;
    }

    public static List<Dictionary<string, object>> FromDataTable(DataTable table)
    {
        var records = new List<Dictionary<string, object>>();

        foreach (DataRow row in table.Rows)
        {
            var record = new Dictionary<string, object>();
            foreach (DataColumn col in table.Columns)
            {
                var value = row[col];
                record[col.ColumnName] = value == DBNull.Value ? null! : value;
            }
            records.Add(record);
        }

        return records;
    }
}
