<#
.SYNOPSIS
  Buduje ScrivenerMcp jako self-contained single-file exe dla win-x64
  i wypisuje fragment JSON do konfiguracji Claude Desktop.

.EXAMPLE
  ./publish.ps1
  ./publish.ps1 -OutputDirectory C:\Narzedzia\ScrivenerMcp
  ./publish.ps1 -Version 1.2.0
#>
[CmdletBinding()]
param(
    [string] $OutputDirectory = (Join-Path $PSScriptRoot 'publish/win-x64'),
    [string] $Configuration = 'Release',
    # Wersja pokazywana przez server_status. Nadają ją workflowy Nightly i Release.
    [string] $Version = '0.0.0-local',
    [switch] $NoConfigSnippet
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src/Scrivener.Mcp/Scrivener.Mcp.csproj'

dotnet publish $project `
    --configuration $Configuration `
    --runtime win-x64 `
    --self-contained true `
    --output $OutputDirectory `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=embedded `
    "-p:Version=$Version"
if ($LASTEXITCODE -ne 0) { throw "dotnet publish zakończył się kodem $LASTEXITCODE" }

$exe = (Resolve-Path (Join-Path $OutputDirectory 'ScrivenerMcp.exe')).Path
Write-Host "Zbudowano: $exe" -ForegroundColor Green

$settings = Join-Path $OutputDirectory 'appsettings.json'
if (-not (Test-Path $settings)) {
    Write-Host "Brak appsettings.json obok exe. Skopiuj appsettings.example.json jako appsettings.json i ustaw ścieżki." -ForegroundColor Yellow
}

if (-not $NoConfigSnippet) {
    $snippet = [ordered]@{
        mcpServers = [ordered]@{
            scrivener = [ordered]@{
                command = $exe
                args    = @()
            }
        }
    } | ConvertTo-Json -Depth 5

    Write-Host ""
    Write-Host "Fragment do claude_desktop_config.json:" -ForegroundColor Cyan
    Write-Host "  Claude Desktop (MSIX): %LOCALAPPDATA%\Packages\Claude_<id>\LocalCache\Roaming\Claude\claude_desktop_config.json"
    Write-Host "  Claude Desktop (instalator klasyczny): %APPDATA%\Claude\claude_desktop_config.json"
    Write-Host ""
    Write-Output $snippet
}
