$ErrorActionPreference = "Stop"
$repositoryRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repositoryRoot
try {
    dotnet run --project src\UrsDBEngine @args
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
