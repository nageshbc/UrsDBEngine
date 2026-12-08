using System.Globalization;
using System.Text.Json;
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
    private static readonly Regex UpdatePattern = new(@"^UPDATE\s+(?<table>\w+)\s+SET\s+(?<assignments>.+?)(?:\s+WHERE\s+(?<where>.+))?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex DeletePattern = new(@"^DELETE\s+FROM\s+(?<table>\w+)(?:\s+WHERE\s+(?<where>.+))?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex CreateIndexPattern = new(@"^CREATE\s+INDEX\s+(?<index>\w+)\s+ON\s+(?<table>\w+)\s*\((?<column>\w+)\)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex DropDatabasePattern = new(@"^DROP\s+DATABASE\s+(?<if>IF\s+EXISTS\s+)?(?<name>\w+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex DropTablePattern = new(@"^DROP\s+TABLE\s+(?<if>IF\s+EXISTS\s+)?(?<name>\w+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex DropIndexPattern = new(@"^DROP\s+INDEX\s+(?<name>\w+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SelectPattern = new(
        @"^SELECT\s+(?<select>.+?)\s+FROM\s+(?<from>\w+)(?:\s+INNER\s+JOIN\s+(?<join>\w+)\s+ON\s+(?<on>.+?))?(?:\s+WHERE\s+(?<where>.+?))?(?:\s+GROUP\s+BY\s+(?<group>.+?))?(?:\s+HAVING\s+(?<having>.+?))?(?:\s+ORDER\s+BY\s+(?<order>\w+(?:\.\w+)?)(?:\s+(?<direction>ASC|DESC))?)?(?:\s+LIMIT\s+(?<limit>\d+))?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ConditionPattern = new(
        @"^(?<left>(?:(?:COUNT|SUM|AVG|MIN|MAX)\s*\(\s*(?:\*|\w+(?:\.\w+)?)\s*\)|\w+(?:\.\w+)?))\s*(?<operator><=|>=|<>|!=|=|<|>)\s*(?<right>.+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex NullConditionPattern = new(@"^(?<column>\w+(?:\.\w+)?)\s+IS\s+(?<not>NOT\s+)?NULL$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex AggregatePattern = new(@"^(?<function>COUNT|SUM|AVG|MIN|MAX)\s*\(\s*(?<column>\*|\w+(?:\.\w+)?)\s*\)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ProjectionPattern = new(
        @"^(?<expression>(?:(?:COUNT|SUM|AVG|MIN|MAX)\s*\(\s*(?:\*|\w+(?:\.\w+)?)\s*\)|\w+(?:\.\w+)?|\*))\s*(?:AS\s+(?<alias>\w+))?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex AssignmentPattern = new(@"^(?<column>\w+)\s*=\s*(?<value>.+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly JsonDatabaseStore store;
    private readonly object sync = new();
    private DatabaseState? currentDatabase;
    private DatabaseState? transactionSnapshot;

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
        lock (sync)
        {
            return ExecuteLocked(sql);
        }
    }

    private SqlResult ExecuteLocked(string sql)
    {
        var statement = sql.Trim().TrimEnd(';').Trim();
        if (statement.Length == 0)
        {
            throw new SqlException("The SQL statement is empty.");
        }

        if (statement.Equals("BEGIN", StringComparison.OrdinalIgnoreCase) ||
            statement.Equals("BEGIN TRANSACTION", StringComparison.OrdinalIgnoreCase))
        {
            BeginTransaction();
            return Message("Transaction started.");
        }

        if (statement.Equals("COMMIT", StringComparison.OrdinalIgnoreCase) ||
            statement.Equals("COMMIT TRANSACTION", StringComparison.OrdinalIgnoreCase))
        {
            CommitTransaction();
            return Message("Transaction committed.");
        }

        if (statement.Equals("ROLLBACK", StringComparison.OrdinalIgnoreCase) ||
            statement.Equals("ROLLBACK TRANSACTION", StringComparison.OrdinalIgnoreCase))
        {
            RollbackTransaction();
            return Message("Transaction rolled back.");
        }

        var match = CreateDatabasePattern.Match(statement);
        if (match.Success)
        {
            if (transactionSnapshot is not null)
            {
                throw new SqlException("CREATE DATABASE is not allowed inside a transaction.");
            }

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
            if (transactionSnapshot is not null)
            {
                throw new SqlException("USE is not allowed inside a transaction.");
            }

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

        match = DropDatabasePattern.Match(statement);
        if (match.Success)
        {
            if (transactionSnapshot is not null)
            {
                throw new SqlException("DROP DATABASE is not allowed inside a transaction.");
            }

            var name = match.Groups["name"].Value;
            try
            {
                var deleted = store.DeleteDatabase(name);
                if (!deleted && !match.Groups["if"].Success)
                {
                    throw new SqlException($"Database '{name}' does not exist.");
                }

                if (currentDatabase?.Name.Equals(name, StringComparison.OrdinalIgnoreCase) == true)
                {
                    currentDatabase = null;
                }

                return Message(deleted ? $"Database '{name}' dropped." : $"Database '{name}' did not exist.");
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

        match = DropTablePattern.Match(statement);
        if (match.Success)
        {
            var name = match.Groups["name"].Value;
            if (!database.Tables.Remove(name) && !match.Groups["if"].Success)
            {
                throw new SqlException($"Table '{name}' does not exist.");
            }

            Save(database);
            return Message($"Table '{name}' dropped if it existed.");
        }

        match = InsertPattern.Match(statement);
        if (match.Success)
        {
            var table = GetTable(database, match.Groups["table"].Value);
            var row = CreateInsertRow(table, match);
            table.Rows.Add(row);
            DatabaseIndexes.Rebuild(table);
            Save(database);
            return Message("1 row inserted.");
        }

        match = UpdatePattern.Match(statement);
        if (match.Success)
        {
            return Update(database, match);
        }

        match = DeletePattern.Match(statement);
        if (match.Success)
        {
            return Delete(database, match);
        }

        match = CreateIndexPattern.Match(statement);
        if (match.Success)
        {
            var table = GetTable(database, match.Groups["table"].Value);
            var columnName = match.Groups["column"].Value;
            RequireColumn(table, columnName);
            var indexName = match.Groups["index"].Value;
            if (database.Tables.Values.SelectMany(candidate => candidate.Indexes)
                .Any(index => index.Name.Equals(indexName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new SqlException($"Index '{indexName}' already exists.");
            }

            var indexDefinition = new IndexDefinition { Name = indexName, Column = columnName };
            table.Indexes.Add(indexDefinition);
            DatabaseIndexes.Rebuild(table);
            Save(database);
            return Message($"Index '{indexName}' created on {table.Name}.{columnName}.");
        }

        match = DropIndexPattern.Match(statement);
        if (match.Success)
        {
            var indexName = match.Groups["name"].Value;
            var table = database.Tables.Values.FirstOrDefault(candidate =>
                candidate.Indexes.Any(index => index.Name.Equals(indexName, StringComparison.OrdinalIgnoreCase)));
            if (table is null)
            {
                throw new SqlException($"Index '{indexName}' does not exist.");
            }

            table.Indexes.RemoveAll(index => index.Name.Equals(indexName, StringComparison.OrdinalIgnoreCase));
            Save(database);
            return Message($"Index '{indexName}' dropped.");
        }

        match = SelectPattern.Match(statement);
        if (match.Success)
        {
            return Select(database, match);
        }

        throw new SqlException("Unsupported SQL. Supported commands include CREATE/USE/DROP DATABASE, CREATE/DROP TABLE, INSERT, UPDATE, DELETE, SELECT, CREATE/DROP INDEX, and BEGIN/COMMIT/ROLLBACK.");
    }

    private void BeginTransaction()
    {
        var database = RequireDatabase();
        if (transactionSnapshot is not null)
        {
            throw new SqlException("A transaction is already active.");
        }

        transactionSnapshot = CloneDatabase(database);
    }

    private void CommitTransaction()
    {
        if (transactionSnapshot is null)
        {
            throw new SqlException("There is no active transaction to commit.");
        }

        var original = transactionSnapshot;
        try
        {
            store.Save(RequireDatabase());
            transactionSnapshot = null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            currentDatabase = original;
            transactionSnapshot = null;
            throw new SqlException($"Transaction commit failed; changes were rolled back: {error.Message}");
        }
    }

    private void RollbackTransaction()
    {
        if (transactionSnapshot is null)
        {
            throw new SqlException("There is no active transaction to roll back.");
        }

        currentDatabase = transactionSnapshot;
        transactionSnapshot = null;
    }

    private static DatabaseState CloneDatabase(DatabaseState database)
    {
        var clone = JsonSerializer.Deserialize<DatabaseState>(JsonSerializer.Serialize(database))
            ?? throw new InvalidOperationException("Could not copy the transaction snapshot.");
        clone.Tables = new Dictionary<string, TableState>(clone.Tables, StringComparer.OrdinalIgnoreCase);
        foreach (var table in clone.Tables.Values)
        {
            table.Rows = table.Rows.Select(row => new Dictionary<string, string?>(row, StringComparer.OrdinalIgnoreCase)).ToList();
            DatabaseIndexes.Rebuild(table);
        }

        return clone;
    }

    private SqlResult Update(DatabaseState database, Match match)
    {
        var table = GetTable(database, match.Groups["table"].Value);
        var assignments = new List<(ColumnDefinition Column, string? Value)>();
        foreach (var item in SplitCsv(match.Groups["assignments"].Value))
        {
            var assignment = AssignmentPattern.Match(item);
            if (!assignment.Success)
            {
                throw new SqlException($"Invalid UPDATE assignment '{item}'. Expected column = value.");
            }

            var column = FindColumn(table, assignment.Groups["column"].Value);
            if (assignments.Any(existing => existing.Column.Name.Equals(column.Name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new SqlException($"Column '{column.Name}' is assigned more than once.");
            }

            assignments.Add((column, ParseAndValidateValue(column, assignment.Groups["value"].Value)));
        }

        if (assignments.Count == 0)
        {
            throw new SqlException("UPDATE requires at least one assignment.");
        }

        var where = match.Groups["where"].Success ? match.Groups["where"].Value : null;
        if (where is not null)
        {
            ValidateConditionExpression(where, [table]);
        }

        var targetRows = table.Rows.Where(row =>
        {
            var context = CreateContext(table, row);
            return where is null || MatchesExpression(context, where);
        }).ToList();

        foreach (var row in targetRows)
        {
            foreach (var (column, value) in assignments)
            {
                row[column.Name] = value;
            }
        }

        DatabaseIndexes.Rebuild(table);
        Save(database);
        return Message($"{targetRows.Count} row(s) updated.");
    }

    private SqlResult Delete(DatabaseState database, Match match)
    {
        var table = GetTable(database, match.Groups["table"].Value);
        var where = match.Groups["where"].Success ? match.Groups["where"].Value : null;
        if (where is not null)
        {
            ValidateConditionExpression(where, [table]);
        }

        var deleted = table.Rows.RemoveAll(row =>
        {
            var context = CreateContext(table, row);
            return where is null || MatchesExpression(context, where);
        });

        DatabaseIndexes.Rebuild(table);
        Save(database);
        return Message($"{deleted} row(s) deleted.");
    }

    private static Dictionary<string, string?> CreateInsertRow(TableState table, Match match)
    {
        var columns = match.Groups["columns"].Success
            ? SplitCsv(match.Groups["columns"].Value).Select(value => value.Trim()).ToList()
            : table.Columns.Select(column => column.Name).ToList();
        var values = SplitCsv(match.Groups["values"].Value);
        if (columns.Count != values.Count || columns.Count == 0)
        {
            throw new SqlException("The number of INSERT columns must match the number of values.");
        }

        if (columns.Distinct(StringComparer.OrdinalIgnoreCase).Count() != columns.Count)
        {
            throw new SqlException("An INSERT column may only be specified once.");
        }

        var row = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var column in table.Columns)
        {
            row[column.Name] = null;
        }

        for (var index = 0; index < columns.Count; index++)
        {
            var column = FindColumn(table, columns[index]);
            row[column.Name] = ParseAndValidateValue(column, values[index]);
        }

        return row;
    }

    private SqlResult Select(DatabaseState database, Match match)
    {
        var firstTable = GetTable(database, match.Groups["from"].Value);
        var tables = new List<TableState> { firstTable };
        var rows = GetCandidateRows(firstTable, match.Groups["where"].Success ? match.Groups["where"].Value : null, out var usedIndex)
            .Select(row => CreateContext(firstTable, row))
            .ToList();

        if (match.Groups["join"].Success)
        {
            var secondTable = GetTable(database, match.Groups["join"].Value);
            tables.Add(secondTable);
            var on = ConditionPattern.Match(match.Groups["on"].Value.Trim());
            if (!on.Success || on.Groups["operator"].Value != "=" ||
                !on.Groups["left"].Value.Contains('.') || !on.Groups["right"].Value.Trim().Contains('.'))
            {
                throw new SqlException("INNER JOIN ON supports equality between table-qualified columns.");
            }

            ValidateColumnReference(on.Groups["left"].Value, tables);
            ValidateColumnReference(on.Groups["right"].Value.Trim(), tables);
            var joinedRows = new List<Dictionary<string, string?>>();
            foreach (var left in rows)
            {
                foreach (var right in secondTable.Rows)
                {
                    var context = new Dictionary<string, string?>(left, StringComparer.OrdinalIgnoreCase);
                    MergeContext(context, secondTable, right);
                    if (Compare(Resolve(context, on.Groups["left"].Value), Resolve(context, on.Groups["right"].Value.Trim()), "="))
                    {
                        joinedRows.Add(context);
                    }
                }
            }

            rows = joinedRows;
        }

        if (match.Groups["where"].Success)
        {
            ValidateConditionExpression(match.Groups["where"].Value, tables);
            rows = rows.Where(row => MatchesExpression(row, match.Groups["where"].Value)).ToList();
        }

        var groupColumns = match.Groups["group"].Success
            ? SplitCsv(match.Groups["group"].Value).Select(value => value.Trim()).ToList()
            : [];
        foreach (var column in groupColumns)
        {
            ValidateColumnReference(column, tables);
        }

        var projections = ParseProjections(SplitCsv(match.Groups["select"].Value), tables);
        var hasAggregate = projections.Any(projection => projection.Function is not null);
        var hasGrouping = groupColumns.Count > 0;
        var hasHaving = match.Groups["having"].Success;

        if (hasHaving && !hasAggregate && !hasGrouping)
        {
            throw new SqlException("HAVING requires GROUP BY or an aggregate query.");
        }

        if (hasGrouping || hasAggregate || hasHaving)
        {
            return SelectGrouped(rows, projections, groupColumns, hasAggregate, match, tables, usedIndex);
        }

        if (projections.Any(projection => projection.Expression == "*") && projections.Count != 1)
        {
            throw new SqlException("SELECT * cannot be combined with other output expressions.");
        }

        if (match.Groups["order"].Success)
        {
            var orderColumn = match.Groups["order"].Value;
            foreach (var projection in projections.Where(projection => projection.Function is null && projection.Expression != "*"))
            {
                foreach (var row in rows)
                {
                    row[projection.Label] = Resolve(row, projection.Expression);
                }
            }

            rows = SortRows(rows, orderColumn, match.Groups["direction"].Value);
        }

        if (match.Groups["limit"].Success)
        {
            rows = rows.Take(int.Parse(match.Groups["limit"].Value, CultureInfo.InvariantCulture)).ToList();
        }

        var expanded = projections.Count == 1 && projections[0].Expression == "*"
            ? tables.SelectMany(table => table.Columns.Select(column => new Projection($"{table.Name}.{column.Name}", column.Name, null, null)))
                .ToList()
            : projections;
        var results = rows.Select(row =>
            (IReadOnlyList<string?>)expanded.Select(projection => Resolve(row, projection.Expression)).ToArray()).ToList();
        var suffix = usedIndex is null ? "" : $" (index {usedIndex})";
        return new SqlResult($"{results.Count} row(s) returned{suffix}.", expanded.Select(projection => projection.Label).ToArray(), results);
    }

    private SqlResult SelectGrouped(
        List<Dictionary<string, string?>> rows,
        List<Projection> projections,
        List<string> groupColumns,
        bool hasAggregate,
        Match match,
        List<TableState> tables,
        string? usedIndex)
    {
        if (projections.Any(projection => projection.Expression == "*"))
        {
            throw new SqlException("SELECT * is not supported with GROUP BY or aggregates.");
        }

        foreach (var projection in projections.Where(projection => projection.Function is null))
        {
            if (!groupColumns.Contains(projection.Expression, StringComparer.OrdinalIgnoreCase))
            {
                throw new SqlException($"Selected column '{projection.Expression}' must appear in GROUP BY or be aggregated.");
            }
        }

        var buckets = groupColumns.Count > 0
            ? rows.GroupBy(row => GroupKey(row, groupColumns)).Select(group => group.ToList()).ToList()
            : hasAggregate || match.Groups["having"].Success ? [rows] : [];
        var resultRows = new List<Dictionary<string, string?>>();
        foreach (var bucket in buckets)
        {
            var context = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            if (bucket.Count > 0)
            {
                foreach (var column in groupColumns)
                {
                    AddGroupedColumn(context, bucket[0], column, tables);
                }
            }

            foreach (var projection in projections.Where(projection => projection.Function is not null))
            {
                var aggregateValue = CalculateAggregate(bucket, projection.Function!, projection.AggregateColumn!);
                context[NormalizeAggregate(projection.Function!, projection.AggregateColumn!)] = aggregateValue;
                context[projection.Label] = aggregateValue;
            }

            foreach (var projection in projections.Where(projection => projection.Function is null))
            {
                context[projection.Label] = bucket.Count == 0 ? null : Resolve(bucket[0], projection.Expression);
            }

            if (match.Groups["having"].Success)
            {
                ValidateHavingExpression(match.Groups["having"].Value, projections, groupColumns);
                if (!MatchesExpression(context, match.Groups["having"].Value))
                {
                    continue;
                }
            }

            resultRows.Add(context);
        }

        if (match.Groups["order"].Success)
        {
            resultRows = SortRows(resultRows, match.Groups["order"].Value, match.Groups["direction"].Value);
        }

        if (match.Groups["limit"].Success)
        {
            resultRows = resultRows.Take(int.Parse(match.Groups["limit"].Value, CultureInfo.InvariantCulture)).ToList();
        }

        var values = resultRows.Select(row =>
            (IReadOnlyList<string?>)projections.Select(projection => Resolve(row, projection.Label)).ToArray()).ToList();
        var suffix = usedIndex is null ? "" : $" (index {usedIndex})";
        return new SqlResult($"{values.Count} row(s) returned{suffix}.", projections.Select(projection => projection.Label).ToArray(), values);
    }

    private static List<Dictionary<string, string?>> GetCandidateRows(TableState table, string? where, out string? usedIndex)
    {
        usedIndex = null;
        if (where is null || SplitBoolean(where, "OR").Count > 1)
        {
            return table.Rows;
        }

        foreach (var condition in SplitBoolean(where, "AND"))
        {
            var match = ConditionPattern.Match(TrimOuterParentheses(condition.Trim()));
            if (!match.Success || match.Groups["operator"].Value != "=")
            {
                continue;
            }

            var columnName = match.Groups["left"].Value;
            if (columnName.Contains('.'))
            {
                var pieces = columnName.Split('.');
                if (!pieces[0].Equals(table.Name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                columnName = pieces[1];
            }

            var index = table.Indexes.FirstOrDefault(candidate => candidate.Column.Equals(columnName, StringComparison.OrdinalIgnoreCase));
            if (index is null)
            {
                continue;
            }

            var value = ParseLiteral(match.Groups["right"].Value);
            var key = DatabaseIndexes.GetKey(table, index.Column, value);
            usedIndex = index.Name;
            return index.Entries.TryGetValue(key, out var positions)
                ? positions.Where(position => position >= 0 && position < table.Rows.Count).Select(position => table.Rows[position]).ToList()
                : [];
        }

        return table.Rows;
    }

    private static List<Projection> ParseProjections(List<string> items, List<TableState> tables)
    {
        var result = new List<Projection>();
        foreach (var item in items)
        {
            var match = ProjectionPattern.Match(item.Trim());
            if (!match.Success)
            {
                throw new SqlException($"Unsupported SELECT expression '{item}'.");
            }

            var expression = match.Groups["expression"].Value;
            var alias = match.Groups["alias"].Success ? match.Groups["alias"].Value : expression;
            var aggregate = AggregatePattern.Match(expression);
            if (aggregate.Success)
            {
                var function = aggregate.Groups["function"].Value.ToUpperInvariant();
                var column = aggregate.Groups["column"].Value;
                if (column != "*")
                {
                    ValidateColumnReference(column, tables);
                }

                result.Add(new Projection(expression, alias, function, column));
            }
            else if (expression != "*")
            {
                ValidateColumnReference(expression, tables);
                result.Add(new Projection(expression, alias, null, null));
            }
            else
            {
                result.Add(new Projection("*", alias, null, null));
            }
        }

        return result;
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
            "SUM" => numbers.Count == 0 ? "NULL" : numbers.Sum().ToString(CultureInfo.InvariantCulture),
            "AVG" => numbers.Count == 0 ? "NULL" : (numbers.Sum() / numbers.Count).ToString(CultureInfo.InvariantCulture),
            "MIN" => numbers.Count == 0 ? "NULL" : numbers.Min().ToString(CultureInfo.InvariantCulture),
            "MAX" => numbers.Count == 0 ? "NULL" : numbers.Max().ToString(CultureInfo.InvariantCulture),
            _ => throw new SqlException($"Unsupported aggregate '{function}'.")
        };
    }

    private static List<Dictionary<string, string?>> SortRows(List<Dictionary<string, string?>> rows, string column, string direction)
    {
        foreach (var row in rows)
        {
            _ = Resolve(row, column);
        }

        return string.Equals(direction, "DESC", StringComparison.OrdinalIgnoreCase)
            ? rows.OrderByDescending(row => Resolve(row, column), SqlValueComparer.Instance).ToList()
            : rows.OrderBy(row => Resolve(row, column), SqlValueComparer.Instance).ToList();
    }

    private static string GroupKey(Dictionary<string, string?> row, List<string> columns) =>
        JsonSerializer.Serialize(columns.Select(column => Resolve(row, column)).ToArray());

    private static void AddGroupedColumn(
        Dictionary<string, string?> target,
        Dictionary<string, string?> source,
        string column,
        List<TableState> tables)
    {
        var value = Resolve(source, column);
        target[column] = value;
        if (!column.Contains('.'))
        {
            return;
        }

        var name = column.Split('.')[1];
        var matches = tables.Count(table => table.Columns.Any(candidate => candidate.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
        if (matches == 1)
        {
            target[name] = value;
        }
    }

    private static void ValidateHavingExpression(string expression, List<Projection> projections, List<string> groupColumns)
    {
        foreach (var term in SplitBoolean(expression, "OR").SelectMany(part => SplitBoolean(part, "AND")))
        {
            var condition = ConditionPattern.Match(TrimOuterParentheses(term.Trim()));
            if (!condition.Success)
            {
                throw new SqlException($"Invalid HAVING condition '{term}'.");
            }

            var left = condition.Groups["left"].Value;
            if (AggregatePattern.IsMatch(left))
            {
                var normalized = NormalizeAggregate(AggregatePattern.Match(left).Groups["function"].Value,
                    AggregatePattern.Match(left).Groups["column"].Value);
                if (!projections.Any(projection => projection.Function is not null &&
                                                   NormalizeAggregate(projection.Function, projection.AggregateColumn!) == normalized))
                {
                    throw new SqlException($"HAVING aggregate '{left}' must also appear in SELECT.");
                }
            }
            else if (!groupColumns.Contains(left, StringComparer.OrdinalIgnoreCase) &&
                     !projections.Any(projection => projection.Label.Equals(left, StringComparison.OrdinalIgnoreCase)))
            {
                throw new SqlException($"HAVING column or alias '{left}' must appear in GROUP BY or SELECT.");
            }
        }
    }

    private static void ValidateConditionExpression(string expression, List<TableState> tables)
    {
        foreach (var term in SplitBoolean(expression, "OR").SelectMany(part => SplitBoolean(part, "AND")))
        {
            var unwrapped = TrimOuterParentheses(term.Trim());
            var nullMatch = NullConditionPattern.Match(unwrapped);
            if (nullMatch.Success)
            {
                ValidateColumnReference(nullMatch.Groups["column"].Value, tables);
                continue;
            }

            var condition = ConditionPattern.Match(unwrapped);
            if (!condition.Success || AggregatePattern.IsMatch(condition.Groups["left"].Value))
            {
                throw new SqlException($"Invalid WHERE condition '{term}'.");
            }

            ValidateColumnReference(condition.Groups["left"].Value, tables);
        }
    }

    private static bool MatchesExpression(Dictionary<string, string?> row, string expression)
    {
        var unwrapped = TrimOuterParentheses(expression.Trim());
        var orParts = SplitBoolean(unwrapped, "OR");
        if (orParts.Count > 1)
        {
            return orParts.Any(part => MatchesExpression(row, part));
        }

        var andParts = SplitBoolean(unwrapped, "AND");
        if (andParts.Count > 1)
        {
            return andParts.All(part => MatchesExpression(row, part));
        }

        var nullMatch = NullConditionPattern.Match(unwrapped);
        if (nullMatch.Success)
        {
            var isNull = Resolve(row, nullMatch.Groups["column"].Value) is null;
            return nullMatch.Groups["not"].Success ? !isNull : isNull;
        }

        var condition = ConditionPattern.Match(unwrapped);
        if (!condition.Success)
        {
            throw new SqlException($"Invalid condition '{expression}'.");
        }

        var left = condition.Groups["left"].Value;
        var aggregate = AggregatePattern.Match(left);
        if (aggregate.Success)
        {
            left = NormalizeAggregate(aggregate.Groups["function"].Value, aggregate.Groups["column"].Value);
        }

        return Compare(Resolve(row, left), ParseLiteral(condition.Groups["right"].Value), condition.Groups["operator"].Value);
    }

    private static List<string> SplitBoolean(string expression, string operation)
    {
        var parts = new List<string>();
        var inString = false;
        var depth = 0;
        var start = 0;
        for (var index = 0; index < expression.Length; index++)
        {
            var character = expression[index];
            if (character == '\'' && inString && index + 1 < expression.Length && expression[index + 1] == '\'')
            {
                index++;
                continue;
            }

            if (character == '\'')
            {
                inString = !inString;
                continue;
            }

            if (inString)
            {
                continue;
            }

            if (character == '(')
            {
                depth++;
                continue;
            }

            if (character == ')')
            {
                depth--;
                continue;
            }

            if (depth != 0 || !expression.AsSpan(index).StartsWith(operation, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var beforeIsBoundary = index == 0 || char.IsWhiteSpace(expression[index - 1]) || expression[index - 1] == ')';
            var afterIndex = index + operation.Length;
            var afterIsBoundary = afterIndex == expression.Length || char.IsWhiteSpace(expression[afterIndex]) || expression[afterIndex] == '(';
            if (!beforeIsBoundary || !afterIsBoundary)
            {
                continue;
            }

            parts.Add(expression[start..index].Trim());
            start = afterIndex;
            index = afterIndex - 1;
        }

        if (parts.Count == 0)
        {
            return [expression.Trim()];
        }

        parts.Add(expression[start..].Trim());
        return parts;
    }

    private static string TrimOuterParentheses(string expression)
    {
        var result = expression;
        while (result.Length >= 2 && result[0] == '(' && result[^1] == ')' && EnclosedByOuterParentheses(result))
        {
            result = result[1..^1].Trim();
        }

        return result;
    }

    private static bool EnclosedByOuterParentheses(string expression)
    {
        var depth = 0;
        var inString = false;
        for (var index = 0; index < expression.Length; index++)
        {
            var character = expression[index];
            if (character == '\'' && inString && index + 1 < expression.Length && expression[index + 1] == '\'')
            {
                index++;
                continue;
            }

            if (character == '\'')
            {
                inString = !inString;
            }
            else if (!inString && character == '(')
            {
                depth++;
            }
            else if (!inString && character == ')' && --depth == 0 && index < expression.Length - 1)
            {
                return false;
            }
        }

        return depth == 0;
    }

    private static string NormalizeAggregate(string function, string column) => $"{function.ToUpperInvariant()}({column})";

    private static string? ParseAndValidateValue(ColumnDefinition column, string literal)
    {
        var value = ParseLiteral(literal);
        if (value is not null && column.Type == "INTEGER")
        {
            if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer))
            {
                throw new SqlException($"Value '{value}' is not an integer for column '{column.Name}'.");
            }

            return integer.ToString(CultureInfo.InvariantCulture);
        }

        return value;
    }

    private static bool Compare(string? left, string? right, string operation)
    {
        if (left is null || right is null)
        {
            return operation switch
            {
                "=" => left is null && right is null,
                "!=" or "<>" => left is null != (right is null),
                _ => false
            };
        }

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

    private static void MergeContext(Dictionary<string, string?> context, TableState table, Dictionary<string, string?> row)
    {
        foreach (var (column, value) in row)
        {
            context[$"{table.Name}.{column}"] = value;
            if (context.ContainsKey(column))
            {
                context.Remove(column);
            }
            else
            {
                context[column] = value;
            }
        }
    }

    private static string? Resolve(Dictionary<string, string?> row, string column)
    {
        if (row.TryGetValue(column.Trim(), out var value))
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
        var depth = 0;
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
            else if (!inString && character == '(')
            {
                depth++;
            }
            else if (!inString && character == ')')
            {
                depth--;
            }

            if (character == ',' && !inString && depth == 0)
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

    private static void ValidateColumnReference(string column, List<TableState> tables)
    {
        if (column.Contains('.'))
        {
            var parts = column.Split('.');
            var table = tables.FirstOrDefault(candidate => candidate.Name.Equals(parts[0], StringComparison.OrdinalIgnoreCase))
                ?? throw new SqlException($"Unknown table qualifier in '{column}'.");
            _ = FindColumn(table, parts[1]);
            return;
        }

        var matches = tables.Count(table => table.Columns.Any(candidate => candidate.Name.Equals(column, StringComparison.OrdinalIgnoreCase)));
        if (matches == 0)
        {
            throw new SqlException($"Unknown column '{column}'.");
        }

        if (matches > 1)
        {
            throw new SqlException($"Column '{column}' is ambiguous; qualify it with a table name.");
        }
    }

    private static void ValidateIdentifier(string name)
    {
        if (!JsonDatabaseStore.IsValidIdentifier(name))
        {
            throw new SqlException($"Invalid identifier '{name}'. Use letters, digits, or underscores; the first character must be a letter or underscore.");
        }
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

    private void Save(DatabaseState database)
    {
        if (transactionSnapshot is not null)
        {
            return;
        }

        try
        {
            store.Save(database);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            currentDatabase = store.LoadDatabase(database.Name);
            throw new SqlException($"Could not save database; changes were not persisted: {error.Message}");
        }
    }

    private static SqlResult Message(string text) => new(text, [], []);

    private sealed record Projection(string Expression, string Label, string? Function, string? AggregateColumn);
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
