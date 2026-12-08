# Getting started

This short walkthrough creates a college database and runs a query. You need the .NET 10 SDK and a PowerShell terminal opened in the repository root.

## 1. Start the engine

```powershell
dotnet run --project src\UrsDBEngine
```

The `ursdb>` prompt accepts SQL statements ending in semicolons. Data is saved under the `data\` directory in the current working directory.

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

Type `EXIT;` to quit. The data remains in `data\college.json`; a later run can reopen it with `USE college;`.

## Try the college lessons

The numbered scripts in [`examples/`](../examples/) build on one another. Run them in order:

```powershell
dotnet run --project src\UrsDBEngine -- --file examples\01-create-database.sql
dotnet run --project src\UrsDBEngine -- --file examples\02-create-tables.sql
dotnet run --project src\UrsDBEngine -- --file examples\03-insert-data.sql
dotnet run --project src\UrsDBEngine -- --file examples\04-select-queries.sql
```

Each later script selects `college` itself. See [installation](installation.md) if the SDK command is unavailable.
