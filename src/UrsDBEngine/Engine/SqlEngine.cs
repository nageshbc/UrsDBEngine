using System.Globalization;
using System.Text.RegularExpressions;
using UrsDBEngine.Storage;

namespace UrsDBEngine.Engine;

public sealed record SqlResult(string Message, IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string?>> Rows);

public sealed class SqlEngine
{
    private static readonly Regex CreateDatabasePattern = new(@"^CREATE\s+DATABASE\s+(?<name>\w+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex UsePattern = new(@"^USE\s+(?<name>\w+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex CreateTablePattern = new(@"^CREATE\s+TABLE\s+(?<name>\w+)\s*\((?<columns>.+)\)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex InsertPattern = new(@"^INSERT\s+INTO\s+(?<table>\w+)\s*(?:\((?<columns>[^)]*)\))?\s*VALUES\s*\((?<values>.*)\)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex CreateIndexPattern = new(@"^CREATE\s+INDEX\s+(?<index>\w+)\s+ON\s+(?<table>\w+)\s*\((?<column>\w+)\)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SelectPattern = new(
        @"^SELECT\s+(?<select>.+?)\s+FROM\s+(?<from>\w+)(?:\s+INNER\s+JOIN\s+(?<join>\w+)\s+ON\s+(?<on>.+?))?(?:\s+WHERE\s+(?<where>.+?))?(?:\s+ORDER\s+BY\s+(?<order>\w+(?:\.\w+)?)(?:\s+(?<direction>ASC|DESC))?)?(?:\s+LIMIT\s+(?<limit>\d+))?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ConditionPattern = new(@"^(?<column>\w+(?:\.\w+)?)\s*(?<operator><=|>=|<>|!=|=|<|>)\s*(?<value>.+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex AggregatePattern = new(@"^(?<function>COUNT|SUM|AVG|MIN|MAX)\s*\(\s*(?<column>\*|\w+(?:\.\w+)?)\s*\)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly JsonDatabaseStore store;
    private DatabaseState? currentDatabase;

    public SqlEngine(string dataDirectory) => store = new JsonDatabaseStore(dataDirectory);

    public static IReadOnlyList<string> SplitStatements(string script)
    {
        var result = new List<string>();
        var current = new System.Text.StringBuilder();
        var inString = false;
        for (var index = 0; index < script.Length; index++)
        {
            var character = script[index];
            if (!inString && character == '-' && index + 1 < script.Length && script[index + 1] == '-')
            {
                while (index < script.Length && script[index] != '\n')
                {
                    index++;
                }

                if (index >= script.Length)
                {
                    break;
                }

                current.Append('\n');
                continue;
            }

            if (character == '\'' && inString && index + 1 < script.Length && script[index + 1] == '\'')
            {
                current.Append("''");
                index++;
                continue;
            }

            if (character == '\'')
            {
                inString = !inString;
            }

            if (character == ';' && !inString)
            {
                var statement = current.ToString().Trim();
                if (statement.Length > 0)
                {
                    result.Add(statement);
                }

                current.Clear();
            }
            else
            {
                current.Append(character);
            }
        }

        if (current.ToString().Trim().Length > 0)
        {
            throw new SqlException("Each SQL statement must end with a semicolon.");
        }

        return result;
    }

    public SqlResult Execute(string sql)
    {
        var statement = sql.Trim().TrimEnd(';').Trim();
        if (statement.Length == 0)
        {
            throw new SqlException("The SQL statement is empty.");
        }

        var match = CreateDatabasePattern.Match(statement);
        if (match.Success)
        {
            var name = match.Groups["name"].Value;
            try
            {
                store.CreateDatabase(name);
                currentDatabase = store.LoadDatabase(name);
                return Message($"Database '{name}' created and selected.");
            }
            catch (InvalidOperationException error)
            {
                throw new SqlException(error.Message);
            }
        }

        match = UsePattern.Match(statement);
        if (match.Success)
        {
            try
            {
                currentDatabase = store.LoadDatabase(match.Groups["name"].Value);
                return Message($"Using database '{currentDatabase.Name}'.");
            }
            catch (InvalidOperationException error)
            {
                throw new SqlException(error.Message);
            }
        }

        var database = RequireDatabase();
        match = CreateTablePattern.Match(statement);
        if (match.Success)
        {
            var tableName = match.Groups["name"].Value;
            ValidateIdentifier(tableName);
            if (database.Tables.ContainsKey(tableName))
            {
                throw new SqlException($"Table '{tableName}' already exists.");
            }

            var columns = ParseColumns(match.Groups["columns"].Value);
            database.Tables[tableName] = new TableState { Name = tableName, Columns = columns };
            Save(database);
            return Message($"Table '{tableName}' created.");
        }

        match = InsertPattern.Match(statement);
        if (match.Success)
        {
            Insert(database, match);
            return Message("1 row inserted.");
        }

        match = CreateIndexPattern.Match(statement);
        if (match.Success)
        {
            var table = GetTable(database, match.Groups["table"].Value);
            var columnName = match.Groups["column"].Value;
            RequireColumn(table, columnName);
            var indexName = match.Groups["index"].Value;
            if (!table.Indexes.Any(index => index.Name.Equals(indexName, StringComparison.OrdinalIgnoreCase)))
            {
                table.Indexes.Add(new IndexDefinition { Name = indexName, Column = columnName });
                Save(database);
            }

            return Message($"Index '{indexName}' recorded on {table.Name}.{columnName}. Indexes are metadata only in this version.");
        }

        match = SelectPattern.Match(statement);
        if (match.Success)
        {
            return Select(database, match);
        }

        throw new SqlException("Unsupported SQL. This version supports CREATE DATABASE, USE, CREATE TABLE, INSERT, CREATE INDEX, and SELECT.");
    }

    private void Insert(DatabaseState database, Match match)
    {
        var table = GetTable(database, match.Groups["table"].Value);
        var columns = match.Groups["columns"].Success
            ? SplitCsv(match.Groups["columns"].Value).Select(value => value.Trim()).ToList()
            : table.Columns.Select(column => column.Name).ToList();
        var values = SplitCsv(match.Groups["values"].Value).Select(ParseLiteral).ToList();
        if (columns.Count != values.Count || columns.Count == 0)
        {
            throw new SqlException("The number of INSERT columns must match the number of values.");
        }

        var row = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var column in table.Columns)
        {
            row[column.Name] = null;
        }

        for (var index = 0; index < columns.Count; index++)
        {
            var column = FindColumn(table, columns[index]);
            var value = values[index];
            if (value is not null && column.Type == "INTEGER" &&
                !long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            {
                throw new SqlException($"Value '{value}' is not an integer for column '{column.Name}'.");
            }

            row[column.Name] = value;
        }

        table.Rows.Add(row);
        Save(database);
    }

    private SqlResult Select(DatabaseState database, Match match)
    {
        var firstTable = GetTable(database, match.Groups["from"].Value);
        var rows = firstTable.Rows.Select(row => CreateContext(firstTable, row)).ToList();
        var tableNames = new List<string> { firstTable.Name };
        if (match.Groups["join"].Success)
        {
            var secondTable = GetTable(database, match.Groups["join"].Value);
            var on = ConditionPattern.Match(match.Groups["on"].Value.Trim());
            if (!on.Success || on.Groups["operator"].Value != "=")
            {
                throw new SqlException("INNER JOIN ON currently supports equality between two column names.");
            }

            var leftColumn = on.Groups["column"].Value;
            var rightColumn = on.Groups["value"].Value.Trim();
            if (!rightColumn.Contains('.') || !leftColumn.Contains('.'))
            {
                throw new SqlException("Qualify both INNER JOIN columns with their table names.");
            }

            var joinedRows = new List<Dictionary<string, string?>>();
            foreach (var left in rows)
                foreach (var right in secondTable.Rows)
                {
                    var context = new Dictionary<string, string?>(left, StringComparer.OrdinalIgnoreCase);
                    foreach (var (key, value) in CreateContext(secondTable, right))
                    {
                        context[key] = value;
                    }

                    if (Compare(Resolve(context, leftColumn), Resolve(context, rightColumn), "="))
                    {
                        joinedRows.Add(context);
                    }
                }

            rows = joinedRows;
            tableNames.Add(secondTable.Name);
        }

        if (match.Groups["where"].Success)
        {
            var conditions = Regex.Split(match.Groups["where"].Value, @"\s+AND\s+", RegexOptions.IgnoreCase);
            rows = rows.Where(row => conditions.All(condition => MatchesCondition(row, condition))).ToList();
        }

        var selectItems = SplitCsv(match.Groups["select"].Value);
        if (selectItems.Count == 1 && AggregatePattern.Match(selectItems[0].Trim()).Success)
        {
            var aggregate = AggregatePattern.Match(selectItems[0].Trim());
            var function = aggregate.Groups["function"].Value.ToUpperInvariant();
            var column = aggregate.Groups["column"].Value;
            var output = CalculateAggregate(rows, function, column);
            return new SqlResult("1 row returned.", [selectItems[0].Trim()], [[output]]);
        }

        if (selectItems.Any(item => AggregatePattern.IsMatch(item.Trim())))
        {
            throw new SqlException("Aggregate functions must be selected by themselves; GROUP BY is not supported.");
        }

        var projections = ParseProjections(selectItems, tableNames, firstTable);
        if (match.Groups["order"].Success)
        {
            var orderColumn = match.Groups["order"].Value;
            foreach (var row in rows)
            {
                _ = Resolve(row, orderColumn);
            }

            var descending = string.Equals(match.Groups["direction"].Value, "DESC", StringComparison.OrdinalIgnoreCase);
            rows = (descending
                ? rows.OrderByDescending(row => Resolve(row, orderColumn), SqlValueComparer.Instance)
                : rows.OrderBy(row => Resolve(row, orderColumn), SqlValueComparer.Instance)).ToList();
        }

        if (match.Groups["limit"].Success)
        {
            rows = rows.Take(int.Parse(match.Groups["limit"].Value, CultureInfo.InvariantCulture)).ToList();
        }

        var results = rows.Select(row => (IReadOnlyList<string?>)projections.Select(projection => Resolve(row, projection.Column)).ToArray()).ToList();
        return new SqlResult($"{results.Count} row(s) returned.", projections.Select(projection => projection.Label).ToArray(), results);
    }

    private static List<(string Column, string Label)> ParseProjections(List<string> items, List<string> tableNames, TableState firstTable)
    {
        if (items.Count == 1 && items[0].Trim() == "*")
        {
            return firstTable.Columns.Select(column => ($"{firstTable.Name}.{column.Name}", column.Name)).ToList();
        }

        var projections = new List<(string Column, string Label)>();
        foreach (var item in items)
        {
            var projection = Regex.Match(item.Trim(), @"^(?<column>\w+(?:\.\w+)?)(?:\s+AS\s+(?<alias>\w+))?$", RegexOptions.IgnoreCase);
            if (!projection.Success)
            {
                throw new SqlException($"Unsupported SELECT expression '{item}'.");
            }

            var column = projection.Groups["column"].Value;
            var label = projection.Groups["alias"].Success ? projection.Groups["alias"].Value : column;
            if (column.Contains('.') && !tableNames.Contains(column.Split('.')[0], StringComparer.OrdinalIgnoreCase))
            {
                throw new SqlException($"Unknown table qualifier in '{column}'.");
            }

            projections.Add((column, label));
        }

        return projections;
    }

    private static string CalculateAggregate(List<Dictionary<string, string?>> rows, string function, string column)
    {
        if (function == "COUNT" && column == "*")
        {
            return rows.Count.ToString(CultureInfo.InvariantCulture);
        }

        var values = rows.Select(row => Resolve(row, column)).Where(value => value is not null).ToList();
        if (function == "COUNT")
        {
            return values.Count.ToString(CultureInfo.InvariantCulture);
        }

        var numbers = values.Select(value => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new SqlException($"Aggregate {function} requires numeric values; '{value}' is not numeric.")).ToList();
        return function switch
        {
            "SUM" => numbers.Sum().ToString(CultureInfo.InvariantCulture),
            "AVG" => numbers.Count == 0 ? "NULL" : (numbers.Sum() / numbers.Count).ToString(CultureInfo.InvariantCulture),
            "MIN" => numbers.Count == 0 ? "NULL" : numbers.Min().ToString(CultureInfo.InvariantCulture),
            "MAX" => numbers.Count == 0 ? "NULL" : numbers.Max().ToString(CultureInfo.InvariantCulture),
            _ => throw new SqlException($"Unsupported aggregate '{function}'.")
        };
    }

    private static bool MatchesCondition(Dictionary<string, string?> row, string condition)
    {
        var match = ConditionPattern.Match(condition.Trim());
        if (!match.Success)
        {
            throw new SqlException($"Invalid WHERE condition '{condition}'.");
        }

        var expected = ParseLiteral(match.Groups["value"].Value);
        return Compare(Resolve(row, match.Groups["column"].Value), expected, match.Groups["operator"].Value);
    }

    private static bool Compare(string? left, string? right, string operation)
    {
        var comparison = decimal.TryParse(left, NumberStyles.Number, CultureInfo.InvariantCulture, out var leftNumber) &&
                         decimal.TryParse(right, NumberStyles.Number, CultureInfo.InvariantCulture, out var rightNumber)
            ? leftNumber.CompareTo(rightNumber)
            : string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
        return operation switch
        {
            "=" => string.Equals(left, right, StringComparison.OrdinalIgnoreCase),
            "!=" or "<>" => !string.Equals(left, right, StringComparison.OrdinalIgnoreCase),
            "<" => comparison < 0,
            ">" => comparison > 0,
            "<=" => comparison <= 0,
            ">=" => comparison >= 0,
            _ => false
        };
    }

    private static Dictionary<string, string?> CreateContext(TableState table, Dictionary<string, string?> row)
    {
        var context = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (column, value) in row)
        {
            context[$"{table.Name}.{column}"] = value;
            context[column] = value;
        }

        return context;
    }

    private static string? Resolve(Dictionary<string, string?> row, string column)
    {
        if (row.TryGetValue(column, out var value))
        {
            return value;
        }

        throw new SqlException($"Unknown or ambiguous column '{column}'.");
    }

    private static List<ColumnDefinition> ParseColumns(string definition)
    {
        var result = new List<ColumnDefinition>();
        foreach (var item in SplitCsv(definition))
        {
            var match = Regex.Match(item.Trim(), @"^(?<name>\w+)\s+(?<type>INTEGER|INT|TEXT|VARCHAR(?:\s*\(\s*\d+\s*\))?)$", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                throw new SqlException($"Invalid column definition '{item}'. Use a name and INTEGER, TEXT, or VARCHAR(n).");
            }

            var name = match.Groups["name"].Value;
            ValidateIdentifier(name);
            if (result.Any(column => column.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new SqlException($"Column '{name}' is defined more than once.");
            }

            var type = match.Groups["type"].Value.StartsWith("INT", StringComparison.OrdinalIgnoreCase) ? "INTEGER" : "TEXT";
            result.Add(new ColumnDefinition { Name = name, Type = type });
        }

        return result;
    }

    private static List<string> SplitCsv(string text)
    {
        var items = new List<string>();
        var current = new System.Text.StringBuilder();
        var inString = false;
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (character == '\'' && inString && index + 1 < text.Length && text[index + 1] == '\'')
            {
                current.Append("''");
                index++;
                continue;
            }

            if (character == '\'')
            {
                inString = !inString;
            }

            if (character == ',' && !inString)
            {
                items.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(character);
            }
        }

        if (inString)
        {
            throw new SqlException("A quoted string is missing its closing apostrophe.");
        }

        items.Add(current.ToString().Trim());
        return items;
    }

    private static string? ParseLiteral(string text)
    {
        var value = text.Trim();
        if (value.Equals("NULL", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (value.Length >= 2 && value[0] == '\'' && value[^1] == '\'')
        {
            return value[1..^1].Replace("''", "'", StringComparison.Ordinal);
        }

        return value;
    }

    private DatabaseState RequireDatabase() =>
        currentDatabase ?? throw new SqlException("No database selected. Run CREATE DATABASE name; or USE name; first.");

    private static TableState GetTable(DatabaseState database, string name) =>
        database.Tables.TryGetValue(name, out var table)
            ? table
            : throw new SqlException($"Table '{name}' does not exist in database '{database.Name}'.");

    private static ColumnDefinition FindColumn(TableState table, string name) =>
        table.Columns.FirstOrDefault(column => column.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? throw new SqlException($"Column '{name}' does not exist in table '{table.Name}'.");

    private static void RequireColumn(TableState table, string name) => _ = FindColumn(table, name);

    private static void ValidateIdentifier(string name)
    {
        if (!JsonDatabaseStore.IsValidIdentifier(name))
        {
            throw new SqlException($"Invalid identifier '{name}'. Use letters, digits, or underscores; the first character must be a letter or underscore.");
        }
    }

    private void Save(DatabaseState database)
    {
        try
        {
            store.Save(database);
        }
        catch (IOException error)
        {
            throw new SqlException($"Could not save database: {error.Message}");
        }
    }

    private static SqlResult Message(string text) => new(text, [], []);
}

internal sealed class SqlValueComparer : IComparer<string?>
{
    public static SqlValueComparer Instance { get; } = new();

    public int Compare(string? left, string? right)
    {
        if (left is null)
        {
            return right is null ? 0 : -1;
        }

        if (right is null)
        {
            return 1;
        }

        return decimal.TryParse(left, NumberStyles.Number, CultureInfo.InvariantCulture, out var leftNumber) &&
               decimal.TryParse(right, NumberStyles.Number, CultureInfo.InvariantCulture, out var rightNumber)
            ? leftNumber.CompareTo(rightNumber)
            : string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
    }
}
