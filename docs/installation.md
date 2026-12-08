# Installation

## Requirements

- Windows 10 or later.
- .NET 10 SDK (not just the runtime); the one-file launcher can install it with winget.
- .NET MAUI Windows workload for the graphical Workbench; the one-file launcher installs it if missing.
- Git, if you are cloning the repository.

Download the SDK from [the official .NET download page](https://dotnet.microsoft.com/download/dotnet/10.0). The SDK supplies `dotnet`, the compiler, and the .NET runtime.

## One-file setup and start

After cloning the repository or downloading and extracting it, double-click `Start-UrsDBEngine.bat` in the repository folder. The launcher:

1. Checks whether the .NET 10 SDK is installed.
2. If it is missing, installs Microsoft's SDK package using `winget`.
3. Checks for and installs the .NET MAUI Windows workload.
4. Restores the Workbench and engine NuGet packages.
5. Opens the repository in VS Code when available. The included `.vscode\mcp.json` preconfigures the local MCP endpoint.
6. Starts the Windows SQL Workbench.

An internet connection is needed if the SDK or packages are not already available. Windows may ask you to approve SDK installation. VS Code Copilot must already be installed and signed in; approve the one-time MCP trust/start prompt after the Workbench says its server is ready. If `winget` is unavailable or installation fails, follow the manual steps below.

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

Start the Windows SQL Workbench manually:

```powershell
dotnet workload install maui-windows
dotnet run --project src\UrsDBEngine.App --artifacts-path "$env:LOCALAPPDATA\UrsDBEngine\build"
```

The Workbench includes a SQL editor, a sample college query, a results panel, and an embedded MCP HTTP endpoint. Its build output and database files are kept under the current user's local application data directory, in `UrsDBEngine\build` and `UrsDBEngine\data` respectively. Separate build output avoids conflicts if the CLI is still open.

Start the command-line prompt instead:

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

For the Workbench's shared HTTP endpoint and client setup, or the CLI stdio server, see [MCP integration](mcp-integration.md).
