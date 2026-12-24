#!/usr/bin/env bash
# Decides whether anything that goes into the package has changed. Reads the paths of changed files (one per line)
# and prints app=true or app=false. Documentation, tests and the rest of CI do not make a new version.
# The release notes use the same list (release-notes.sh).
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
