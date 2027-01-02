#!/usr/bin/env bash
# Tests scripts/ci/health-changed.sh.
# Run: scripts/tests/health-changed.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/health-changed.sh"
failures=0

check() {
  local name="$1" expected="$2" actual
  shift 2
  actual="$(printf '%s\n' "$@" | "$script")"
  if [ "$actual" = "packages=$expected" ]; then
    echo "ok   $name"
  else
    echo "FAIL $name: expected packages=$expected, got $actual"
    failures=$((failures + 1))
  fi
}

check "code only" false src/Scrivener.Core/IO/Services/AtomicFileWriter.cs
check "another workflow" false .github/workflows/ci.yml
check "no files" false ""
check "a project file" true src/Scrivener.Core/Scrivener.Core.csproj
check "package versions" true Directory.Packages.props
check "the license list" true .github/license-allowlist.json
check "Health itself" true .github/workflows/health.yml
check "the package check" true scripts/ci/check-vulnerable-packages.sh
check "this script" true scripts/ci/health-changed.sh
check "a project file among code" true src/A.cs tests/B/B.csproj src/C.cs

[ "$failures" -eq 0 ] || exit 1
