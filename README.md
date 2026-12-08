# UrsDBEngine

**A small, local SQL database engine for learning how databases work.**

UrsDBEngine is an educational project: it accepts a deliberately small SQL dialect, stores databases as readable JSON files, and exposes a command-line interface. It is not a replacement for a production database.

> **Status:** early MVP. The feature checklist below describes the code in this repository today. The project currently targets the .NET 10 SDK.

## What is UrsDBEngine?

A database engine is software that accepts requests to store and retrieve data. UrsDBEngine is a compact example you can run locally, inspect, and change while learning about SQL parsing, query execution, and persistence.

## Why are we building it?

Commercial database servers contain many interacting parts. UrsDBEngine aims to make the first steps approachable: start with a small codebase, run familiar SQL, and follow each request from input to saved data.

## Who is it for?

- Students exploring databases and SQL.
- Developers learning how a database engine is structured.
- Contributors who want a small project for implementing and testing database concepts.

## How is it different from SQL Server and MySQL?

SQL Server and MySQL are production database systems designed for real applications, concurrent users, security, reliability, and large workloads. UrsDBEngine is a single-process learning project with a narrow SQL subset and JSON-file persistence. It has no production-grade transactions, permissions, network server, or performance guarantees. Its purpose is to be easy to explore, not to compete with those products.

## Features and SQL support

| Feature | Status | Notes |
|---|---|---|
| Local command-line SQL prompt | Supported | Multi-line input; terminate statements with `;`; `EXIT;` quits |
| Run a SQL script | Supported | `--file PATH`; reports SQL errors with a non-zero exit code |
| Create and select a database | Supported | `CREATE DATABASE name;` also selects it; `USE name;` selects an existing database |
| Create tables | Supported | `INTEGER`, `TEXT`, and `VARCHAR(n)` (treated as `TEXT`; length is not enforced) |
| Insert rows | Supported | `INSERT INTO ... VALUES ...`; optional column list; integer values are checked |
| Select and project columns | Supported | `SELECT *` or named columns; `AS` aliases |
| Filter and sort | Supported | Comparisons `=`, `!=`, `<>`, `<`, `>`, `<=`, `>=`; combine filters with `AND`; `ORDER BY`; `LIMIT` |
| Inner join | Supported | One `INNER JOIN`; equality in `ON`; qualify both join columns and use table-qualified columns in joined queries |
| Aggregates | Supported | One `COUNT`, `SUM`, `AVG`, `MIN`, or `MAX` expression per query; no `GROUP BY` |
| Create index declaration | Partial | `CREATE INDEX` validates and records metadata; it does **not** speed up queries |
| Persistence | Supported | One JSON file per database in the selected data directory |
| SQL comments | Supported | `--` line comments |
| `UPDATE`, `DELETE`, `DROP`, `GROUP BY`, transactions | Not supported | See [the roadmap](#development-roadmap) |
| MCP server integration | Not implemented | See [MCP integration](docs/mcp-integration.md) |

Use only syntax listed as supported. The [examples](examples/) are executable against this version.

## Install on Windows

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

From the repository root:

```powershell
dotnet run --project src\UrsDBEngine
```

By default, the engine creates a `data\` folder in the current working directory. To choose another location:

```powershell
dotnet run --project src\UrsDBEngine -- --data-dir C:\temp\ursdb-data
```

You can execute a script without opening the prompt:

```powershell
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

The `examples\` directory contains eight short lessons. Run them in order from PowerShell; the `USE college;` statements in later files select the database created in step 1:

```powershell
dotnet run --project src\UrsDBEngine -- --file examples\01-create-database.sql
dotnet run --project src\UrsDBEngine -- --file examples\02-create-tables.sql
dotnet run --project src\UrsDBEngine -- --file examples\03-insert-data.sql
dotnet run --project src\UrsDBEngine -- --file examples\04-select-queries.sql
```

Continue with `05-where-conditions.sql` through `08-indexes.sql`. For example, the college join returns:

```text
students.name | enrollments.course
Ari | Databases
Mina | Databases
Mina | Networks
```

The complete, single-file demo is [college-demo.sql](sample-databases/college-demo.sql). Index examples record metadata only; query plans are not optimized.

## Project structure

```text
UrsDBEngine/
├── src/UrsDBEngine/          # CLI, SQL engine, JSON storage
├── tests/
│   ├── UnitTests/            # Focused engine tests
│   └── IntegrationTests/     # End-to-end database workflows
├── docs/                     # Beginner guides and engine notes
├── examples/                 # Ordered, executable SQL lessons
├── sample-databases/         # College demo seed script
├── benchmarks/               # Benchmark status and future plan
├── scripts/                  # PowerShell helper scripts
├── .github/                  # CI, issue forms, pull request template
├── UrsDBEngine.slnx
├── CONTRIBUTING.md
└── README.md
```

## Architecture

```mermaid
flowchart LR
    User[User or SQL script] --> CLI[.NET command-line app]
    CLI --> Split[Statement splitter]
    Split --> Engine[SQL command parser and executor]
    Engine --> Select[Filter, join, aggregate, sort]
    Engine --> Store[JSON database store]
    Store --> Files[(One JSON file per database)]
    Select --> Result[Text result table]
    Result --> CLI
```

The implementation is intentionally small: it recognizes supported statement shapes, executes them against table rows, and saves mutations as JSON. It does not use a mature SQL parser or a query optimizer. Read [database-architecture.md](docs/database-architecture.md) and [query-execution.md](docs/query-execution.md) for the walkthrough.

## How SQL works internally

1. The CLI gathers input until it sees a semicolon outside a quoted string.
2. The statement splitter separates commands and ignores `--` line comments.
3. `SqlEngine` matches a supported command, checks the database, table, column, and values, then performs that operation.
4. Reads build result rows, apply supported filters and joins, calculate an optional aggregate, then sort or limit the result.
5. Writes serialize the changed database to its JSON file.

More detail: [sql-parser.md](docs/sql-parser.md), [storage-engine.md](docs/storage-engine.md), and [query-execution.md](docs/query-execution.md).

## Technology stack

- C# and .NET 10.
- `System.Text.Json` for local persistence.
- xUnit for unit and integration tests.
- GitHub Actions for build and test automation.
- No third-party runtime packages.

## Development roadmap

1. **MVP (current):** create databases/tables, insert/select, basic filters, one inner join, scalar aggregates, and JSON persistence.
2. **Reliability:** define null and constraint behavior, improve validation and error reporting, test malformed and interrupted storage operations.
3. **Query learning:** introduce a structured parser and clearer query plans; implement grouping and real indexes only with focused tests.
4. **Database concepts:** design transactions and safe concurrent access before claiming either feature.
5. **Integrations:** explore a documented MCP interface after the core command and storage behavior stabilizes.

Roadmap items are plans, not current features.

## Contributing

Students and developers are welcome to contribute small, tested improvements. Start with [CONTRIBUTING.md](CONTRIBUTING.md), run `dotnet test UrsDBEngine.slnx`, and include an example plus documentation when changing supported SQL. Issue forms and the pull request template are in `.github/`.

## Current limitations

- Single process and local files only; no TCP/network server or authentication.
- No transactions, rollback, concurrent-writer safety, or crash-recovery guarantees.
- Only the documented SQL subset is parsed; no `UPDATE`, `DELETE`, `DROP`, aliases for tables, `OR`, or `GROUP BY`.
- `CREATE INDEX` records an index declaration but query execution still scans rows.
- Tables are stored as JSON row dictionaries; no page format, buffer pool, or cost-based optimizer.
- Not intended for sensitive or production data.

## Screenshots

No CLI screenshot is included yet. A screenshot should be added only after capturing the real application output; see the project issue tracker or open a contribution if you would like to provide one.

## License and acknowledgements

UrsDBEngine is distributed under the [MIT License](LICENSE). It uses the .NET platform and xUnit test framework. Thanks to the maintainers and contributors of those open-source projects.
