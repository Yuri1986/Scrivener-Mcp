#!/usr/bin/env bash
# Formats the whole solution with dotnet format (the cleanup step CI checks with git diff --exit-code).
# Two passes, because a fix from the first one can leave whitespace for the second.
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet format ScrivenerMcp.slnx --severity info
dotnet format ScrivenerMcp.slnx --severity info
dotnet format ScrivenerMcp.slnx --verify-no-changes --severity info
