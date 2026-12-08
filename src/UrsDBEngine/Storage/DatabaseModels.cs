namespace UrsDBEngine.Storage;

public sealed class DatabaseState
{
    public string Name { get; set; } = "";
    public Dictionary<string, TableState> Tables { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class TableState
{
    public string Name { get; set; } = "";
    public List<ColumnDefinition> Columns { get; set; } = [];
    public List<Dictionary<string, string?>> Rows { get; set; } = [];
    public List<IndexDefinition> Indexes { get; set; } = [];
}

public sealed class ColumnDefinition
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
}

public sealed class IndexDefinition
{
    public string Name { get; set; } = "";
    public string Column { get; set; } = "";
    public Dictionary<string, List<int>> Entries { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public static class DatabaseIndexes
{
    public static void Rebuild(TableState table)
    {
        foreach (var index in table.Indexes)
        {
            var entries = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
            for (var rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
            {
                var value = table.Rows[rowIndex].GetValueOrDefault(index.Column);
                var key = GetKey(table, index.Column, value);
                if (!entries.TryGetValue(key, out var positions))
                {
                    positions = [];
                    entries[key] = positions;
                }

                positions.Add(rowIndex);
            }

            index.Entries = entries;
        }
    }

    public static string GetKey(TableState table, string columnName, string? value)
    {
        if (value is null)
        {
            return "N:";
        }

        var column = table.Columns.First(candidate => candidate.Name.Equals(columnName, StringComparison.OrdinalIgnoreCase));
        if (column.Type == "INTEGER" &&
            long.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var integer))
        {
            value = integer.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return "V:" + value;
    }
}
