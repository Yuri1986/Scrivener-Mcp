#!/usr/bin/env bash
# Kończy się kodem 1, gdy rozwiązanie w bieżącym katalogu używa pakietu NuGet ze znaną podatnością,
# bezpośrednio lub pośrednio. Sam `dotnet list package --vulnerable` zawsze zwraca 0, więc decyduje raport JSON.
set -euo pipefail

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
# Audyt przy restore wyłączony: przy ostrzeżeniach jako błędach przerwałby, zanim powstanie lista.
dotnet restore ScrivenerMcp.slnx -p:NuGetAudit=false
dotnet list ScrivenerMcp.slnx package --vulnerable --include-transitive --format json > "$work/report.json"
jq -r '.projects[] | .path as $project | .frameworks[]? | (.topLevelPackages // []) + (.transitivePackages // [])
  | .[] | "\($project | split("/") | last): \(.id) \(.resolvedVersion) \([.vulnerabilities[]?.advisoryurl] | join(" "))"' "$work/report.json" \
  | sort -u > "$work/found.txt"
if [ -s "$work/found.txt" ]; then
  cat "$work/found.txt"
  echo "::error::Pakiety ze znaną podatnością: $(wc -l < "$work/found.txt")"
  exit 1
fi
echo "Brak pakietów ze znaną podatnością."
