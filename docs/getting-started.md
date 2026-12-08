# Getting started

This short walkthrough creates a college database and runs a query. On Windows, double-click `Start-UrsDBEngine.bat` to check/install the .NET 10 SDK and MAUI Windows workload, restore packages, open the repository in VS Code when available, and start the graphical SQL Workbench. The included VS Code MCP file connects Copilot Chat to the local engine; accept its one-time trust prompt after the Workbench reports that MCP is ready. You can run SQL in the Workbench editor. To follow the command-line prompt instructions below, install the SDK and open PowerShell in the repository root.

## 1. Start the engine

```powershell
dotnet run --project src\UrsDBEngine
```

The `ursdb>` prompt accepts SQL statements ending in semicolons. CLI data is saved under the `data\` directory in the current working directory. The Workbench stores data below the user's local application data directory.

## 2. Create and select a database

```sql
CREATE DATABASE college;
```

Creating a database also selects it for this process.

## 3. Create a table and add rows

```sql
CREATE TABLE students (id INTEGER, name TEXT, year INTEGER);
INSERT INTO students VALUES (1, 'Ari', 1);
INSERT INTO students VALUES (2, 'Mina', 2);
```

## 4. Read the rows

```sql
SELECT name, year FROM students WHERE year >= 2;
```

Expected output:

```text
name | year
Mina | 2
```

Type `EXIT;` to quit the CLI. The data remains in `data\college.json`; a later run can reopen it with `USE college;`.

## Try the college lessons

The numbered scripts in [`examples/`](../examples/) build on one another. Run them in order:

```powershell
dotnet run --project src\UrsDBEngine -- --file examples\01-create-database.sql
dotnet run --project src\UrsDBEngine -- --file examples\02-create-tables.sql
dotnet run --project src\UrsDBEngine -- --file examples\03-insert-data.sql
dotnet run --project src\UrsDBEngine -- --file examples\04-select-queries.sql
```

Each later script selects `college` itself. Run the later lessons in order to practise filters, joins, aggregates, indexes, data changes, and transactions:

```powershell
dotnet run --project src\UrsDBEngine -- --file examples\05-where-conditions.sql
dotnet run --project src\UrsDBEngine -- --file examples\06-joins.sql
dotnet run --project src\UrsDBEngine -- --file examples\07-aggregations.sql
dotnet run --project src\UrsDBEngine -- --file examples\08-indexes.sql
dotnet run --project src\UrsDBEngine -- --file examples\09-data-changes.sql
dotnet run --project src\UrsDBEngine -- --file examples\10-transactions.sql
```

The index lesson demonstrates equality lookup; the transaction lesson demonstrates both rollback and commit. See [SQL basics](sql-basics.md) for supported statements, [transactions](transactions.md) for transaction boundaries, and [installation](installation.md) if the SDK command is unavailable.
