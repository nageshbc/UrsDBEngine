using UrsDBEngine.Engine;

var dataDirectory = Path.Combine(Environment.CurrentDirectory, "data");
string? inputFile = null;

for (var index = 0; index < args.Length; index++)
{
    if (args[index] == "--data-dir" && index + 1 < args.Length)
    {
        dataDirectory = Path.GetFullPath(args[++index]);
    }
    else if (args[index] == "--file" && index + 1 < args.Length)
    {
        inputFile = Path.GetFullPath(args[++index]);
    }
    else
    {
        Console.Error.WriteLine($"Unknown or incomplete option: {args[index]}");
        Console.Error.WriteLine("Usage: UrsDBEngine [--data-dir PATH] [--file PATH]");
        return 2;
    }
}

try
{
    var engine = new SqlEngine(dataDirectory);
    if (inputFile is not null)
    {
        if (!File.Exists(inputFile))
        {
            Console.Error.WriteLine($"SQL file not found: {inputFile}");
            return 2;
        }

        return await ExecuteScriptAsync(engine, await File.ReadAllTextAsync(inputFile)) ? 0 : 1;
    }

    Console.WriteLine("UrsDBEngine - educational SQL database");
    Console.WriteLine("Type SQL ending with ';'. Use EXIT; to quit.");
    var buffer = new System.Text.StringBuilder();
    while (true)
    {
        Console.Write(buffer.Length == 0 ? "ursdb> " : "   ...> ");
        var line = Console.ReadLine();
        if (line is null)
        {
            break;
        }

        buffer.AppendLine(line);
        if (!line.Contains(';'))
        {
            continue;
        }

        var sql = buffer.ToString();
        buffer.Clear();
        if (sql.Trim().Equals("EXIT;", StringComparison.OrdinalIgnoreCase))
        {
            break;
        }

        await ExecuteScriptAsync(engine, sql);
    }
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Storage error: {error.Message}");
    return 1;
}

return 0;

static async Task<bool> ExecuteScriptAsync(SqlEngine engine, string script)
{
    var succeeded = true;
    foreach (var statement in SqlEngine.SplitStatements(script))
    {
        if (statement.Trim().Equals("EXIT", StringComparison.OrdinalIgnoreCase))
        {
            return succeeded;
        }

        try
        {
            var result = engine.Execute(statement);
            Console.WriteLine(result.Message);
            if (result.Columns.Count > 0)
            {
                Console.WriteLine(string.Join(" | ", result.Columns));
                foreach (var row in result.Rows)
                {
                    Console.WriteLine(string.Join(" | ", row.Select(value => value ?? "NULL")));
                }
            }
        }
        catch (SqlException error)
        {
            succeeded = false;
            Console.Error.WriteLine($"SQL error: {error.Message}");
        }
    }

    await Task.CompletedTask;
    return succeeded;
}
