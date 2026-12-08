# MCP integration

The Model Context Protocol (MCP) lets compatible applications connect to tools exposed by another program. UrsDBEngine includes a local stdio MCP server built with the official .NET MCP SDK.

## Start the server

From the repository root, choose a data directory and start the engine in MCP mode:

```powershell
dotnet run --project src\UrsDBEngine -- --mcp --data-dir C:\temp\ursdb-data
```

In MCP mode, standard input and output carry the protocol messages. Do not type SQL into that terminal; connect an MCP client instead. Diagnostic logs go to standard error so they do not corrupt the protocol stream.

## Connect a compatible client

MCP client setup varies. For clients that use a JSON stdio server configuration, the server entry has this general shape (replace the paths with real paths on your computer):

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

Use your MCP client's documentation for the exact location and format of its server configuration. The .NET 10 SDK must be installed, and the paths must point to the cloned project and a writable data directory.

## Available tool

The server exposes one tool:

- **`execute_sql`** accepts one SQL statement ending with `;`.
- Its text result contains a JSON object with `Message`, `Columns`, and `Rows`.
- It uses the same SQL dialect and `SqlEngine` behavior as the command-line app. Select or create a database before using table commands.

For example, after connecting, a client can call the tool with:

```sql
CREATE DATABASE mcp_demo;
```

Then call it again with:

```sql
CREATE TABLE notes (id INTEGER, body TEXT);
```

Each call handles one SQL statement. Use the same MCP server process to keep its selected database and active transaction state.

## Safety and limitations

`execute_sql` is not read-only. It can execute supported `UPDATE`, `DELETE`, `DROP`, and transaction statements. A compatible client may therefore change or remove local data. Connect only clients you trust, use a dedicated data directory, and back up data you need.

This is a local stdio process, not a network SQL service. MCP does not add authentication or permissions. Transaction and storage limitations still apply; see [transactions](transactions.md) and [storage engine](storage-engine.md).
