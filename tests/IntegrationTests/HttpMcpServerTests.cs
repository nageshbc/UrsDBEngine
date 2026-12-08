using System.Net;
using System.Net.Sockets;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using UrsDBEngine.Engine;
using UrsDBEngine.Mcp;

namespace UrsDBEngine.IntegrationTests;

public sealed class HttpMcpServerTests
{
    [Fact]
    public async Task HttpServerSharesTheSqlEngineWithMcpClients()
    {
        var dataDirectory = Path.Combine(Path.GetTempPath(), "ursdb-http-mcp-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            var engine = new SqlEngine(dataDirectory);
            await using var server = new HttpMcpServer(engine, GetAvailablePort());
            await server.StartAsync();

            var transport = new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = server.Endpoint,
                TransportMode = HttpTransportMode.StreamableHttp
            });
            await using var client = await McpClient.CreateAsync(transport);

            var tools = await client.ListToolsAsync();
            Assert.Contains(tools, tool => tool.Name == "execute_sql");

            await ExecuteSqlAsync(client, "CREATE DATABASE ui_demo;");
            await ExecuteSqlAsync(client, "CREATE TABLE notes (id INTEGER, body TEXT);");
            await ExecuteSqlAsync(client, "INSERT INTO notes VALUES (1, 'MCP shares this engine');");

            var result = await ExecuteSqlAsync(client, "SELECT body FROM notes;");
            Assert.Contains("MCP shares this engine", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
            Assert.Equal("1", engine.Execute("SELECT COUNT(*) FROM notes").Rows[0][0]);
        }
        finally
        {
            if (Directory.Exists(dataDirectory))
            {
                Directory.Delete(dataDirectory, recursive: true);
            }
        }
    }

    private static async Task<CallToolResult> ExecuteSqlAsync(McpClient client, string sql) =>
        await client.CallToolAsync("execute_sql", new Dictionary<string, object?> { ["sql"] = sql });

    private static int GetAvailablePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
