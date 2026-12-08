# Troubleshooting

## `dotnet` is not recognized

Install the .NET 10 **SDK**, then close and reopen PowerShell. Run `dotnet --version` to verify that the command is on `PATH`.

## The project targets an unavailable framework

Install the .NET 10 SDK. This repository targets `net10.0`; older SDKs may not build it.

## `No database selected`

Run `CREATE DATABASE name;` or `USE name;` before creating a table or querying rows. Creating a database automatically selects it for that process. Every new process must select the database again.

## Database or table does not exist

Check spelling and database selection. Database files persist under `data\` by default, relative to the process working directory. To use a known location, pass `--data-dir C:\temp\ursdb-data`.

## Unsupported SQL

Check the [support table](../README.md#features-and-sql-support) and [SQL basics](sql-basics.md). UrsDBEngine supports a documented subset, not arbitrary SQL. Table aliases, multiple joins, expression assignments such as `SET year = year + 1`, primary keys, and `GROUP BY` expressions that are not simple columns are not supported.

## Script reports an SQL error

Every CLI/script statement must end in `;`. Check table and column names, quote text with single quotes, and provide whole-number values for `INTEGER` columns. In a script, statements that succeeded before a failure are not automatically undone. Inside a transaction, a SQL error also does not automatically roll back; explicitly run `ROLLBACK;` if you want to discard earlier changes.

## Query is not using an index

The engine only uses a single-column index for equality predicates on the first table in a `SELECT`. `OR`, range comparisons, and other predicates can require a scan. Check the `SELECT` result message for `(index index_name)` when an index was selected. See [indexing](indexing.md).

## A transaction does not appear isolated

Transactions are scoped to one engine instance. Queries through that same instance can see uncommitted changes. Another process is not coordinated and may read stale data or overwrite it. Do not use transactions for concurrent workloads.

## MCP client cannot connect

Confirm that the .NET 10 SDK is installed, that the configured command and project/data paths are correct, and that the client supports local stdio MCP servers. In MCP mode, stdin/stdout are reserved for protocol messages; do not type SQL into that console. See [MCP integration](mcp-integration.md).

## Cannot write database files

Make sure the chosen data directory is writable and is not being modified by another process. Try a fresh directory, for example `--data-dir C:\temp\ursdb-data`.

## Tests cannot restore packages

The engine and test projects restore NuGet packages. Check network access to NuGet, then retry `dotnet restore UrsDBEngine.slnx`.
