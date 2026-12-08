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
}
