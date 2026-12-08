# Database architecture

UrsDBEngine is a single-process .NET command-line program. A database is a JSON file in the chosen data directory.

```mermaid
flowchart TD
    Prompt[Prompt or --file input] --> Split[Statement splitter]
    Split --> Engine[SqlEngine]
    MCP[MCP stdio execute_sql] --> Engine
    Engine --> Validate[Command and schema checks]
    Validate --> Read[Filter, join, group, aggregate, sort]
    Validate --> Index[Equality index candidates]
    Validate --> Write[Change database model]
    Read --> Print[CLI prints result]
    Read --> ToolResult[MCP JSON text result]
    Index --> Read
    Write --> Json[JsonDatabaseStore]
    Json --> File[(database-name.json)]
```

## Main parts

- **CLI (`Program.cs`)** collects interactive input or reads a script and prints messages and result rows.
- **Statement splitter (`SqlEngine.SplitStatements`)** separates SQL commands at semicolons outside quoted strings and skips `--` line comments.
- **SQL engine (`Engine/SqlEngine.cs`)** recognizes a supported command, validates it, and performs the operation.
- **Data model (`Storage/DatabaseModels.cs`)** represents databases, tables, columns, rows, and equality-index entries.
- **JSON store (`Storage/JsonDatabaseStore.cs`)** reads and writes one file per database.
- **MCP tools (`Mcp/UrsDbTools.cs`)** expose the same SQL engine through one local stdio tool; the tool can modify data.

## A request through the engine

For `INSERT INTO students VALUES (1, 'Ari');`, the CLI passes the statement to `SqlEngine`. The engine finds the selected database and table, parses the values, checks that the integer column contains a valid integer, adds a row, and saves the database JSON.

For `SELECT name FROM students WHERE year = 2;`, an index on `year` can provide candidate row positions. The engine still checks the filter and projects the requested column. The CLI formats results as text; an MCP client receives JSON text.

`BEGIN` snapshots the selected database in memory. Statements in that transaction update the in-memory model, and `COMMIT` writes the result through the JSON store; `ROLLBACK` restores the snapshot.

## What this architecture does not provide

There is no TCP SQL listener, user management, page cache, write-ahead log, cost-based query optimizer, full transaction isolation, or safe multi-process coordination. JSON makes the project inspectable; it is not a scalable storage format.
