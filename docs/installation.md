# Installation

## Requirements

- Windows 10 or later.
- .NET 10 SDK (not just the runtime); the one-file launcher can install it with winget.
- Git, if you are cloning the repository.

Download the SDK from [the official .NET download page](https://dotnet.microsoft.com/download/dotnet/10.0). The SDK supplies `dotnet`, the compiler, and the .NET runtime.

## One-file setup and start

After cloning the repository or downloading and extracting it, double-click `Start-UrsDBEngine.bat` in the repository folder. The launcher:

1. Checks whether the .NET 10 SDK is installed.
2. If it is missing, installs Microsoft's SDK package using `winget`.
3. Restores the project's NuGet packages.
4. Starts the interactive SQL prompt.

An internet connection is needed if the SDK or packages are not already available. Windows may ask you to approve the SDK installation. If `winget` is unavailable or installation fails, follow the manual steps below.

## Get the source

Clone the repository, then change into its directory:

```powershell
git clone <repository-url>
Set-Location UrsDBEngine
```

## Verify and build

```powershell
dotnet --version
dotnet restore UrsDBEngine.slnx
dotnet build UrsDBEngine.slnx
dotnet test UrsDBEngine.slnx
```

The version command should report a `10.0.x` SDK. Restore downloads the engine's MCP server and hosting packages as well as the test dependencies.

## Run

Manual interactive prompt:

```powershell
dotnet run --project src\UrsDBEngine
```

Run a SQL file:

```powershell
dotnet run --project src\UrsDBEngine -- --file examples\01-create-database.sql
```

Use a custom database directory:

```powershell
dotnet run --project src\UrsDBEngine -- --data-dir C:\temp\ursdb-data
```

The database directory is created when a database is created. Keep it backed up if you care about its contents.

Start the local MCP stdio server for a compatible client:

```powershell
dotnet run --project src\UrsDBEngine -- --mcp --data-dir C:\temp\ursdb-data
```

See [MCP integration](mcp-integration.md) for client configuration and tool details.
