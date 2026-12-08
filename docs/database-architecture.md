# Database architecture

UrsDBEngine is a single-process .NET command-line program. A database is a JSON file in the chosen data directory.

```mermaid
flowchart TD
    Prompt[Prompt or --file input] --> Split[Statement splitter]
    Split --> Dispatch[SqlEngine command recognition]
    Dispatch --> Validate[Database and schema checks]
    Validate --> Read[Build rows, filter, join, aggregate, sort]
    Validate --> Write[Change database model]
    Read --> Print[CLI prints result]
    Write --> Json[JsonDatabaseStore]
    Json --> File[(database-name.json)]
```

## Main parts

- **CLI (`Program.cs`)** collects interactive input or reads a script and prints messages and result rows.
- **Statement splitter (`SqlEngine.SplitStatements`)** separates SQL commands at semicolons outside quoted strings and skips `--` line comments.
- **SQL engine (`Engine/SqlEngine.cs`)** recognizes a supported command, validates it, and performs the operation.
- **Data model (`Storage/DatabaseModels.cs`)** represents databases, tables, columns, rows, and index declarations.
- **JSON store (`Storage/JsonDatabaseStore.cs`)** reads and writes one file per database.

## A request through the engine

For `INSERT INTO students VALUES (1, 'Ari');`, the CLI passes the statement to `SqlEngine`. The engine finds the selected database and table, parses the values, checks that the integer column contains a valid integer, adds a row, and saves the database JSON.

For `SELECT name FROM students;`, the engine loads the table rows in memory, projects the requested column, and returns a result that the CLI prints.

## What this architecture does not provide

There is no network listener, user management, page cache, write-ahead log, query optimizer, transaction manager, or safe multi-process coordination. JSON makes the project inspectable; it is not a scalable storage format.
