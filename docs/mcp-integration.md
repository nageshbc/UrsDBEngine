# MCP integration

The Model Context Protocol (MCP) lets an AI application call tools provided by another program. UrsDBEngine does not include an AI model or require an API key: connect a compatible MCP client of your choice.

## Use MCP with the Windows Workbench

1. Double-click `Start-UrsDBEngine.bat`. It opens the repository in VS Code when available and starts the Workbench.
2. Keep the Workbench open until its status says MCP is ready at `http://127.0.0.1:5187/mcp`.
3. In VS Code, start the `ursdb` server from `.vscode/mcp.json` when prompted. The configuration is included with the project; no URL needs to be copied or pasted.
4. Open Copilot Chat in Agent mode and enable the UrsDBEngine tool. Copilot must already be installed and signed in.

If configuring another VS Code workspace manually, use this HTTP server entry:

   ```json
   {
     "servers": {
       "ursdb": {
         "type": "http",
         "url": "http://127.0.0.1:5187/mcp"
       }
     }
   }
   ```

   Follow the client's documentation for the exact configuration location and reload/restart steps.

The Workbench UI and MCP client share one `SqlEngine` instance and its selected database while the app remains open. Workbench data is stored in the user's local application data directory under `UrsDBEngine\data`. The HTTP listener binds only to `127.0.0.1`, so it is available only to clients on the same computer. The endpoint is not available after the app closes.

## Use the command-line stdio server

The CLI can also run an independent stdio MCP server:

```powershell
dotnet run --project src\UrsDBEngine -- --mcp --data-dir C:\temp\ursdb-data
```

In this mode, standard input and output carry protocol messages. Do not type SQL into that terminal; connect an MCP client instead. Diagnostic logs go to standard error. A generic JSON stdio configuration has this shape (replace the paths as needed):

```json
{
  "servers": {
    "ursdb": {
      "type": "stdio",
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "C:\\path\\to\\UrsDBEngine\\src\\UrsDBEngine",
        "--",
        "--mcp",
        "--data-dir",
        "C:\\path\\to\\ursdb-data"
      ]
    }
  }
}
```

Use the same running stdio process to retain its selected database and transaction state.

## Available tool and safety

Both server modes expose `execute_sql`, which accepts one SQL statement using the engine's supported dialect. Select or create a database before using table commands. For example:

```sql
CREATE DATABASE mcp_demo;
```

Then call the tool again with:

```sql
CREATE TABLE notes (id INTEGER, body TEXT);
```

The tool is not read-only. Supported SQL includes statements that insert, update, delete, drop, and change transaction state. Review AI-generated SQL before running it, connect only trusted MCP clients, and back up data you need. MCP provides a way to connect tools; it does not provide an AI model, authentication, user permissions, or a production network database service.

See [transactions](transactions.md) and [storage engine](storage-engine.md) for engine limitations.
