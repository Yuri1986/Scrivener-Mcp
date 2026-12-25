# Formats the whole solution with dotnet format (the cleanup step CI checks with git diff --exit-code).
# Two passes, because a fix from the first one can leave whitespace for the second.
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
dotnet format ScrivenerMcp.slnx --severity info
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet format ScrivenerMcp.slnx --severity info
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet format ScrivenerMcp.slnx --verify-no-changes --severity info
exit $LASTEXITCODE
