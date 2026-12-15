param(
    [ValidateSet('Build', 'Test', 'Run')]
    [string]$Action = 'Build'
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$cacheRoot = Join-Path $projectRoot '.tools'
New-Item -ItemType Directory -Force -Path "$cacheRoot\temp","$cacheRoot\nuget","$cacheRoot\cli","$cacheRoot\http" | Out-Null
$env:TEMP = "$cacheRoot\temp"
$env:TMP = $env:TEMP
$env:NUGET_PACKAGES = "$cacheRoot\nuget"
$env:NUGET_HTTP_CACHE_PATH = "$cacheRoot\http"
$env:DOTNET_CLI_HOME = "$cacheRoot\cli"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
dotnet build "$projectRoot\MemoryGame.sln" --configuration Release --nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
if ($Action -eq 'Test') {
    dotnet "$projectRoot\MemoryGame.Tests\bin\Release\net9.0-windows\MemoryGame.Tests.dll"
    exit $LASTEXITCODE
}
if ($Action -eq 'Run') {
    & "$projectRoot\MemoryGame\bin\Release\net9.0-windows\MemoryGame.exe"
}
