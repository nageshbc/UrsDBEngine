using System.Text;
using UrsDBEngine.Engine;
using UrsDBEngine.Mcp;

namespace UrsDBEngine.App;

public partial class MainPage : ContentPage
{
    private const string ExampleSql = """
        DROP DATABASE IF EXISTS workbench_demo;
        CREATE DATABASE workbench_demo;
        CREATE TABLE students (id INTEGER, name TEXT, year INTEGER);
        INSERT INTO students VALUES (1, 'Ari', 1);
        INSERT INTO students VALUES (2, 'Mina', 2);
        SELECT id, name, year FROM students ORDER BY id;
        """;

    private readonly SqlEngine engine;
    private readonly HttpMcpServer mcpServer;
    private bool mcpStartupAttempted;

    public MainPage(SqlEngine engine, HttpMcpServer mcpServer)
    {
        InitializeComponent();
        this.engine = engine;
        this.mcpServer = mcpServer;
        DataDirectoryLabel.Text = Path.Combine(FileSystem.AppDataDirectory, "data");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (mcpStartupAttempted)
        {
            return;
        }

        mcpStartupAttempted = true;
        try
        {
            await mcpServer.StartAsync();
            McpStatusLabel.Text = $"MCP server ready at {mcpServer.Endpoint}";
        }
        catch (Exception error) when (error is IOException or InvalidOperationException)
        {
            McpStatusLabel.Text = $"MCP server unavailable: {error.Message}";
        }
    }

    private async void OnRunClicked(object? sender, EventArgs e)
    {
        RunButton.IsEnabled = false;
        ExecutionStatusLabel.Text = "Running...";

        try
        {
            var result = await Task.Run(() => ExecuteScript(SqlEditor.Text ?? ""));
            ResultsEditor.Text = result.Output;
            ExecutionStatusLabel.Text = result.Succeeded
                ? $"{result.StatementCount} statement(s) completed"
                : "Stopped at SQL error";
        }
        catch (SqlException error)
        {
            ResultsEditor.Text = $"SQL error: {error.Message}";
            ExecutionStatusLabel.Text = "SQL error";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ResultsEditor.Text = $"Storage error: {error.Message}";
            ExecutionStatusLabel.Text = "Storage error";
        }
        finally
        {
            RunButton.IsEnabled = true;
        }
    }

    private void OnLoadExampleClicked(object? sender, EventArgs e)
    {
        SqlEditor.Text = ExampleSql;
        ResultsEditor.Text = "";
        ExecutionStatusLabel.Text = "Example loaded";
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        SqlEditor.Text = "";
        ResultsEditor.Text = "";
        ExecutionStatusLabel.Text = "Ready";
    }

    private async void OnCopyMcpAddressClicked(object? sender, EventArgs e)
    {
        await Clipboard.Default.SetTextAsync(mcpServer.Endpoint.ToString());
        ExecutionStatusLabel.Text = "MCP address copied";
    }

    private async void OnOpenMcpGuideClicked(object? sender, EventArgs e)
    {
        await Launcher.Default.OpenAsync("https://github.com/nageshbc/UrsDBEngine/blob/main/docs/mcp-integration.md");
    }

    private ScriptRunResult ExecuteScript(string script)
    {
        var statements = SqlEngine.SplitStatements(script);
        if (statements.Count == 0)
        {
            return new("Enter a SQL statement ending with a semicolon.", false, 0);
        }

        var output = new StringBuilder();
        var completed = 0;
        foreach (var statement in statements)
        {
            try
            {
                AppendResult(output, engine.Execute(statement));
                completed++;
            }
            catch (SqlException error)
            {
                output.AppendLine($"SQL error: {error.Message}");
                return new(output.ToString(), false, completed);
            }
        }

        return new(output.ToString(), true, completed);
    }

    private static void AppendResult(StringBuilder output, SqlResult result)
    {
        output.AppendLine(result.Message);
        if (result.Columns.Count == 0)
        {
            output.AppendLine();
            return;
        }

        output.AppendLine(string.Join(" | ", result.Columns));
        foreach (var row in result.Rows)
        {
            output.AppendLine(string.Join(" | ", row.Select(value => value ?? "NULL")));
        }

        output.AppendLine();
    }

    private sealed record ScriptRunResult(string Output, bool Succeeded, int StatementCount);
}
