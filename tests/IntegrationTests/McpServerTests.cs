using System.Diagnostics;
using System.Text.Json;
using UrsDBEngine.Engine;

namespace UrsDBEngine.IntegrationTests;

public sealed class McpServerTests
{
    [Fact]
    public async Task StdioServerAdvertisesToolAndRunsSql()
    {
        var dataDirectory = Path.Combine(Path.GetTempPath(), "ursdb-mcp-tests-" + Guid.NewGuid().ToString("N"));
        var engineAssembly = Path.Combine(AppContext.BaseDirectory, "UrsDBEngine.dll");
        Assert.True(File.Exists(engineAssembly), $"Engine assembly not found: {engineAssembly}");

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
                WorkingDirectory = Path.GetTempPath(),
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
        process.StartInfo.ArgumentList.Add(engineAssembly);
        process.StartInfo.ArgumentList.Add("--mcp");
        process.StartInfo.ArgumentList.Add("--data-dir");
        process.StartInfo.ArgumentList.Add(dataDirectory);

        try
        {
            Assert.True(process.Start());
            var input = process.StandardInput;
            var output = process.StandardOutput;
            input.AutoFlush = true;

            var initialize = await SendRequestAsync(input, output, new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "initialize",
                @params = new
                {
                    protocolVersion = "2025-06-18",
                    capabilities = new { },
                    clientInfo = new { name = "UrsDBEngine integration test", version = "1.0" }
                }
            });
            Assert.False(initialize.RootElement.TryGetProperty("error", out var initializeError), initializeError.ToString());
            await input.WriteLineAsync(JsonSerializer.Serialize(new { jsonrpc = "2.0", method = "notifications/initialized" }));

            var tools = await SendRequestAsync(input, output, new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/list",
                @params = new { }
            });
            Assert.Contains(
                tools.RootElement.GetProperty("result").GetProperty("tools").EnumerateArray(),
                tool => tool.GetProperty("name").GetString() == "execute_sql");

            await CallToolAsync(input, output, 3, "CREATE DATABASE mcp_test;");
            await CallToolAsync(input, output, 4, "CREATE TABLE notes (id INTEGER, body TEXT);");
            await CallToolAsync(input, output, 5, "INSERT INTO notes VALUES (1, 'MCP works');");
            var query = await CallToolAsync(input, output, 6, "SELECT body FROM notes;");

            var text = query.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString();
            Assert.Contains("MCP works", text);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }

            if (Directory.Exists(dataDirectory))
            {
                Directory.Delete(dataDirectory, recursive: true);
            }
        }
    }

    private static async Task<JsonDocument> CallToolAsync(StreamWriter input, StreamReader output, int id, string sql) =>
        await SendRequestAsync(input, output, new
        {
            jsonrpc = "2.0",
            id,
            method = "tools/call",
            @params = new { name = "execute_sql", arguments = new { sql } }
        });

    private static async Task<JsonDocument> SendRequestAsync(StreamWriter input, StreamReader output, object request)
    {
        await input.WriteLineAsync(JsonSerializer.Serialize(request));
        var line = await output.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15))
            ?? throw new InvalidOperationException("MCP server closed stdout before responding.");
        return JsonDocument.Parse(line);
    }
}
