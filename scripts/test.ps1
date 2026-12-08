$ErrorActionPreference = "Stop"
$repositoryRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repositoryRoot
try {
    dotnet test UrsDBEngine.slnx
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
