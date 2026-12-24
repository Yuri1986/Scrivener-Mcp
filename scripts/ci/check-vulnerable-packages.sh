#!/usr/bin/env bash
# Exits with code 1 when the solution in the current directory uses a NuGet package with a known vulnerability,
# directly or transitively. `dotnet list package --vulnerable` itself always returns 0, so the JSON report decides.
set -euo pipefail

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
# The restore audit is off: with warnings as errors it would stop before the list is made.
dotnet restore ScrivenerMcp.slnx -p:NuGetAudit=false
dotnet list ScrivenerMcp.slnx package --vulnerable --include-transitive --format json > "$work/report.json"
jq -r '.projects[] | .path as $project | .frameworks[]? | (.topLevelPackages // []) + (.transitivePackages // [])
  | .[] | "\($project | split("/") | last): \(.id) \(.resolvedVersion) \([.vulnerabilities[]?.advisoryurl] | join(" "))"' "$work/report.json" \
  | sort -u > "$work/found.txt"
if [ -s "$work/found.txt" ]; then
  cat "$work/found.txt"
  echo "::error::Packages with a known vulnerability: $(wc -l < "$work/found.txt")"
  exit 1
fi
echo "No packages with a known vulnerability."
