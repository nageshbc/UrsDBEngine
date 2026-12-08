# UrsDBEngine

**A small, local SQL database engine for learning how databases work.**

UrsDBEngine is an educational project: it accepts a deliberately small SQL dialect, stores databases as readable JSON files, and exposes a command-line interface. It is not a replacement for a production database.

> **Status:** educational SQL engine. The feature checklist below describes the code in this repository today. It targets the .NET 10 SDK and supports a deliberately limited SQL dialect, not the full SQL standard.

## What is UrsDBEngine?

A database engine is software that accepts requests to store and retrieve data. UrsDBEngine is a compact example you can run locally, inspect, and change while learning about SQL parsing, query execution, and persistence.

## Why are we building it?

Commercial database servers contain many interacting parts. UrsDBEngine aims to make the first steps approachable: start with a small codebase, run familiar SQL, and follow each request from input to saved data.

## Who is it for?

- Students exploring databases and SQL.
- Developers learning how a database engine is structured.
- Contributors who want a small project for implementing and testing database concepts.

## How is it different from SQL Server and MySQL?

SQL Server and MySQL are production database systems designed for real applications, concurrent users, security, reliability, and large workloads. UrsDBEngine is a local learning project with a narrow SQL subset and JSON-file persistence. Its purpose is to be easy to explore, not to compete with those products.

## Features and SQL support

| Feature | Status | Notes |
|---|---|---|
| Windows SQL Workbench | Supported | .NET MAUI desktop app with SQL editor, sample query, results panel, and live execution status |
| Local command-line SQL prompt | Supported | Multi-line input; terminate statements with `;`; `EXIT;` quits |
| Run a SQL script | Supported | `--file PATH`; reports SQL errors with a non-zero exit code |
| Create, select, and drop databases | Supported | `CREATE DATABASE name;` also selects it; `USE name;`; `DROP DATABASE [IF EXISTS] name;` |
| Create tables | Supported | `INTEGER`, `TEXT`, and `VARCHAR(n)` (treated as `TEXT`; length is not enforced) |
| Insert rows | Supported | `INSERT INTO ... VALUES ...`; optional column list; integer values are checked |
| Update and delete rows | Supported | `UPDATE ... SET ... [WHERE ...]`; `DELETE FROM ... [WHERE ...]`; filters support `AND`, `OR`, comparisons, and `IS [NOT] NULL` |
| Drop tables and indexes | Supported | `DROP TABLE [IF EXISTS]`; `DROP INDEX name;` |
| Select and project columns | Supported | `SELECT *` or named columns; `AS` aliases |
| Filter and sort | Supported | Comparisons `=`, `!=`, `<>`, `<`, `>`, `<=`, `>=`; `AND`, `OR`, parentheses, `IS [NOT] NULL`; `ORDER BY`; `LIMIT` |
| Inner join | Supported | One `INNER JOIN`; equality in `ON`; qualify both join columns and use table-qualified columns in joined queries |
| Aggregates and grouping | Supported | `COUNT`, `SUM`, `AVG`, `MIN`, `MAX`; multiple aggregates; `GROUP BY` and `HAVING` |
| Indexes | Supported | Single-column indexes accelerate simple equality filters on the first `SELECT` table; maintained for row changes and rebuilt when a database loads |
| Transactions | Supported | `BEGIN [TRANSACTION]`, `COMMIT`, `ROLLBACK`; in-process snapshot and deferred JSON save, scoped to one engine instance |
| Persistence | Supported | One JSON file per database in the selected data directory; writes flush a temporary file before replacing the database file |
| SQL comments | Supported | `--` line comments |
| MCP server integration | Supported | Workbench starts a loopback HTTP endpoint and shares its live engine with compatible clients; CLI also supports stdio (`--mcp`). `execute_sql` can change data ([setup](docs/mcp-integration.md)) |

This is the project's documented SQL subset, not full SQL-standard compatibility. Important boundaries are listed under [Current limitations](#current-limitations). The [examples](examples/) are executable against this version.

## Install on Windows

### One-file quick start

After cloning the repository or downloading and extracting it, double-click `Start-UrsDBEngine.bat`. It checks for the .NET 10 SDK, installs it with `winget` if needed, installs the MAUI Windows workload if needed, restores the project packages, opens the repository in VS Code when available, and starts the SQL Workbench. VS Code loads the included MCP configuration; start the UrsDBEngine server in VS Code after the Workbench reports that MCP is ready. An internet connection is needed for downloads, and Copilot must be installed and signed in.

### Manual setup

1. Install the **.NET 10 SDK** from [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0). The SDK includes the runtime and build tools.
2. Open PowerShell in the cloned `UrsDBEngine` repository folder.
3. Check that the SDK is available:

   ```powershell
   dotnet --version
   ```

4. Build and test:

   ```powershell
   dotnet build UrsDBEngine.slnx
   dotnet test UrsDBEngine.slnx
   ```

See [installation.md](docs/installation.md) for additional detail.

## Start the engine

For the automatic setup, double-click `Start-UrsDBEngine.bat`. To start the graphical Workbench manually from the repository root:

```powershell
dotnet workload install maui-windows
dotnet run --project src\UrsDBEngine.App --artifacts-path "$env:LOCALAPPDATA\UrsDBEngine\build"
```

The Workbench keeps build outputs in a separate local folder so building it does not overwrite a running CLI executable. It stores databases under your Windows local application data folder in `UrsDBEngine\data`. To use the command-line prompt instead:

```powershell
dotnet run --project src\UrsDBEngine
```

The CLI creates a `data\` folder in the current working directory by default. To choose another location or execute a script:

```powershell
dotnet run --project src\UrsDBEngine -- --data-dir C:\temp\ursdb-data
dotnet run --project src\UrsDBEngine -- --file examples\01-create-database.sql
```

## Your first SQL query

At the `ursdb>` prompt, enter these statements (each ends with a semicolon):

```sql
CREATE DATABASE practice;
CREATE TABLE students (id INTEGER, name TEXT);
INSERT INTO students VALUES (1, 'Ari');
SELECT id, name FROM students;
```

The final query prints:

```text
id | name
1 | Ari
```

The new database is stored as `data\practice.json`. For a guided college-data tutorial, see [getting-started.md](docs/getting-started.md).

## Sample SQL and expected output

Enter the statements into the Workbench's SQL editor and choose **Run SQL**. The editor accepts multiple semicolon-terminated statements. You can also use the `examples\` directory, which contains ten short lessons; run them in order from PowerShell (the `USE college;` statements in later files select the database created in step 1):

```powershell
dotnet run --project src\UrsDBEngine -- --file examples\01-create-database.sql
dotnet run --project src\UrsDBEngine -- --file examples\02-create-tables.sql
dotnet run --project src\UrsDBEngine -- --file examples\03-insert-data.sql
dotnet run --project src\UrsDBEngine -- --file examples\04-select-queries.sql
```

Continue with `05-where-conditions.sql` through `10-transactions.sql` in order. For example, the college join returns:

```text
students.name | enrollments.course
Ari | Databases
Mina | Databases
Mina | Networks
```

Grouping the same sample data returns:

```text
course | total | credits
Databases | 2 | 8
Networks | 1 | 3
```

The complete, single-file demo is [college-demo.sql](sample-databases/college-demo.sql). The index lesson demonstrates a real equality lookup; other predicates still scan rows.

## Project structure

```text
UrsDBEngine/
├── src/
│   ├── UrsDBEngine/          # CLI, SQL engine, JSON storage, MCP servers
│   └── UrsDBEngine.App/      # Windows MAUI SQL Workbench
├── tests/
│   ├── UnitTests/            # Focused engine tests
│   └── IntegrationTests/     # End-to-end database workflows
├── docs/                     # Beginner guides and engine notes
├── examples/                 # Ordered, executable SQL lessons
├── sample-databases/         # College demo seed script
├── benchmarks/               # Benchmark status and future plan
├── scripts/                  # PowerShell helper scripts
├── .github/                  # CI, issue forms, pull request template
├── .vscode/mcp.json          # VS Code Copilot connection to the local Workbench
├── UrsDBEngine.slnx
├── Start-UrsDBEngine.bat     # Windows setup and one-click SQL prompt
├── CONTRIBUTING.md
└── README.md
```

## Architecture

```mermaid
flowchart LR
    User[User or SQL script] --> CLI[.NET command-line app]
    User --> UI[Windows SQL Workbench]
    CLI --> Split[Statement splitter]
    UI --> Engine[Shared SQL engine]
    Split --> Engine
    Engine --> Select[Filter, join, group, aggregate, sort]
    Engine --> Index[Equality index lookup]
    Engine --> Store[JSON database store]
    Store --> Files[(One JSON file per database)]
    Index --> Select
    Select --> Result[Query result]
    Result --> CLI
    Result --> UI
    Result --> Tool
    MCP[MCP stdio client] --> Tool[execute_sql tool]
    Host[Trusted MCP client] --> HttpMCP[Loopback HTTP MCP server]
    HttpMCP --> Tool
    Tool --> Engine
```

The implementation is intentionally small: both the CLI and Workbench use the same engine, which recognizes supported statement shapes, executes them against in-memory table rows, uses an equality index when possible, and saves mutations as JSON. The Workbench's MCP endpoint is available only while the app is running and uses the same live engine as the editor. It does not use a mature SQL parser or a general query optimizer. Read [database-architecture.md](docs/database-architecture.md) and [query-execution.md](docs/query-execution.md) for the walkthrough.

## How SQL works internally

1. The CLI gathers input until it sees a semicolon outside a quoted string.
2. The statement splitter separates commands and ignores `--` line comments.
3. `SqlEngine` matches a supported command, checks the database, table, column, and values, then performs that operation.
4. Reads build result rows, apply supported filters and joins, calculate an optional aggregate, then sort or limit the result.
5. Writes update the in-memory model and save the changed database to its JSON file. During a transaction, writes wait until `COMMIT`; `ROLLBACK` restores the in-memory snapshot.

More detail: [sql-parser.md](docs/sql-parser.md), [storage-engine.md](docs/storage-engine.md), [indexing.md](docs/indexing.md), [transactions.md](docs/transactions.md), and [query-execution.md](docs/query-execution.md).

## Technology stack

- C# and .NET 10.
- .NET MAUI for the Windows desktop SQL Workbench.
- `System.Text.Json` for local persistence.
- Official Model Context Protocol .NET SDK for local stdio and loopback HTTP servers.
- Microsoft.Extensions.Hosting for MCP server hosting.
- xUnit for unit and integration tests.
- GitHub Actions for build and test automation.

## Development roadmap

1. **Learning and correctness:** add focused tests for SQL edge cases, storage failures, and transaction boundaries.
2. **Parser:** consider a structured parser and clearer query plans as the supported dialect grows.
3. **Storage reliability:** investigate recovery after interrupted writes, schema constraints, and multi-process writer coordination.
4. **Query execution:** explore additional join strategies and index types without promising production performance.
5. **MCP safety and usability:** document client setup and consider configurable restrictions for tools that can modify data.

These are possible future improvements, not promises or currently supported features.

## Contributing

Students and developers are welcome to contribute small, tested improvements. Start with [CONTRIBUTING.md](CONTRIBUTING.md), run `dotnet test UrsDBEngine.slnx`, and include an example plus documentation when changing supported SQL. Issue forms and the pull request template are in `.github/`.

## Current limitations

- Local files only; no TCP database server, authentication, user permissions, or role management. MCP is a local stdio interface, not a network SQL service.
- Transactions are scoped to one `SqlEngine` instance. There is no multi-process locking or coordination, write-ahead log, or full crash-recovery guarantee. A SQL error does not automatically abort an active transaction.
- Only the documented SQL subset is parsed. It does not include table aliases, multiple joins, primary/foreign-key constraints, `UNIQUE`, `CREATE TABLE IF NOT EXISTS`, or many standard SQL features.
- Indexes accelerate equality conditions on one indexed column; range conditions and other predicates still scan rows. There is no `EXPLAIN` command, multi-column index, or cost-based planner.
- Tables are held in memory as row dictionaries and saved as JSON documents; large databases can be slow and use substantial memory.
- MCP `execute_sql` accepts supported SQL including statements that modify or drop data. Only connect trusted local MCP clients and back up data you need.
- Not intended for sensitive or production data.

## Screenshots

No CLI screenshot is included yet. A screenshot should be added only after capturing the real application output; see the project issue tracker or open a contribution if you would like to provide one.

## License and acknowledgements

UrsDBEngine is distributed under the [MIT License](LICENSE). It uses .NET, the official .NET MCP SDK, Microsoft.Extensions.Hosting, and xUnit. Thanks to the maintainers and contributors of those open-source projects.
