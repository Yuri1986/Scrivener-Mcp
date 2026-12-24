#!/usr/bin/env bash
# Rozstrzyga, czy zmieniło się to, co trafia do paczki. Czyta ścieżki zmienionych plików (po jednej w wierszu)
# i wypisuje app=true albo app=false. Dokumentacja, testy i reszta CI nie dają nowej wersji.
# Z tej samej listy korzystają informacje o wydaniu (release-notes.sh).
#
#   git diff --name-only <tag> HEAD | scripts/ci/app-changed.sh
set -euo pipefail

app=false
while IFS= read -r path || [ -n "$path" ]; do
  case "$path" in
    *.md) ;;
    src/* | Directory.Build.props | Directory.Packages.props | global.json | *.slnx | publish.ps1 | LICENSE | \
      .github/workflows/package.yml)
      app=true ;;
  esac
done
echo "app=$app"
