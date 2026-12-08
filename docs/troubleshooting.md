# Troubleshooting

## `dotnet` is not recognized

Install the .NET 10 **SDK**, then close and reopen PowerShell. Run `dotnet --version` to verify the command is on `PATH`.

## The project targets an unavailable framework

Install the .NET 10 SDK. This repository targets `net10.0`; older SDKs may not build it.

## `No database selected`

Run `CREATE DATABASE name;` or `USE name;` before creating a table or querying rows. Creating a database automatically selects it for that process.

## Database or table does not exist

Check spelling and database selection. Each new engine process starts without a selected database, even though saved database files remain. Run `USE college;` to open an existing database.

## Unsupported SQL

Check the [support table](../README.md#features-and-sql-support) and [SQL basics](sql-basics.md). This version rejects commands such as `UPDATE`, `DELETE`, `OR`, and `GROUP BY`.

## Script fails with a SQL error

Every command must end in `;`. Check that table/column names exist and integer columns contain integer values. In script mode, successful statements before the failing statement remain saved.

## Cannot write database files

Make sure the chosen data directory is writable and is not blocked by another process. Use `--data-dir C:\temp\ursdb-data` to test with a fresh directory.

## Tests cannot restore packages

The test projects use xUnit packages from NuGet. Check network access to NuGet, then retry `dotnet restore UrsDBEngine.slnx`.
