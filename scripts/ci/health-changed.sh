#!/usr/bin/env bash
# Decides whether a pull request needs every check of Health or only CodeQL. Reads the paths of changed files (one per
# line) and prints packages=true when one of them decides about packages, their licenses or Health itself, otherwise
# packages=false.
#
#   gh api --paginate "repos/<repo>/pulls/<number>/files" --jq '.[].filename' | scripts/ci/health-changed.sh
set -euo pipefail

packages=false
while IFS= read -r path || [ -n "$path" ]; do
  case "$path" in
    *.csproj | Directory.Packages.props | .github/license-allowlist.json | .github/workflows/health.yml | \
      scripts/ci/check-vulnerable-packages.sh | scripts/ci/health-changed.sh)
      packages=true ;;
  esac
done
echo "packages=$packages"
