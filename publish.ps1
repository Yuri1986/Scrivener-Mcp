<#
.SYNOPSIS
  Builds ScrivenerMcp as a self-contained single-file exe for win-x64
  and prints a JSON snippet for the Claude Desktop configuration.

.EXAMPLE
  ./publish.ps1
  ./publish.ps1 -OutputDirectory C:\Tools\ScrivenerMcp
  ./publish.ps1 -Version 1.2.0
#>
[CmdletBinding()]
param(
    [string] $OutputDirectory = (Join-Path $PSScriptRoot 'publish/win-x64'),
    [string] $Configuration = 'Release',
    # Version shown by server_status. Set by the Nightly and Release workflows.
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
if ($LASTEXITCODE -ne 0) { throw "dotnet publish exited with code $LASTEXITCODE" }

$exe = (Resolve-Path (Join-Path $OutputDirectory 'ScrivenerMcp.exe')).Path
Write-Host "Built: $exe" -ForegroundColor Green

$settings = Join-Path $OutputDirectory 'appsettings.json'
if (-not (Test-Path $settings)) {
    Write-Host "No appsettings.json next to the exe. Copy appsettings.example.json as appsettings.json and set the paths." -ForegroundColor Yellow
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
    Write-Host "Snippet for claude_desktop_config.json:" -ForegroundColor Cyan
    Write-Host "  Claude Desktop (MSIX): %LOCALAPPDATA%\Packages\Claude_<id>\LocalCache\Roaming\Claude\claude_desktop_config.json"
    Write-Host "  Claude Desktop (classic installer): %APPDATA%\Claude\claude_desktop_config.json"
    Write-Host ""
    Write-Output $snippet
}
