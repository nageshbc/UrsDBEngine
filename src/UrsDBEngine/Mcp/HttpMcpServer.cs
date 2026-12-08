using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using UrsDBEngine.Engine;

namespace UrsDBEngine.Mcp;

public sealed class HttpMcpServer(SqlEngine engine, int port = HttpMcpServer.DefaultPort) : IAsyncDisposable
{
    public const int DefaultPort = 5187;

    private readonly int port = ValidatePort(port);
    private WebApplication? application;
    private bool started;

    public Uri Endpoint => new($"http://127.0.0.1:{port}/mcp");

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (application is not null)
        {
            return;
        }

        var builder = WebApplication.CreateBuilder([]);
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        builder.Services.AddSingleton(engine);
        builder.Services.AddMcpServer()
            .WithHttpTransport()
            .WithTools<UrsDbTools>();

        application = builder.Build();
        application.MapMcp("/mcp");
        await application.StartAsync(cancellationToken);
        started = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (application is null)
        {
            return;
        }

        if (started)
        {
            await application.StopAsync();
        }

        await application.DisposeAsync();
        application = null;
        started = false;
    }

    private static int ValidatePort(int value) =>
        value is > 0 and <= 65535
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "The MCP port must be between 1 and 65535.");
}
