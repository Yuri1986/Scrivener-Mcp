#!/usr/bin/env bash
# One issue per periodic check: on failure it opens the issue or adds a comment to the open one,
# and closes it once the check passes again. The issue is recognised by its exact title.
#
#   scripts/ci/report-issue.sh <failure|success> <title> [<body>]
#
# Requires GH_TOKEN (issues: write), GITHUB_REPOSITORY and RUN_URL.
set -euo pipefail

status="$1" title="$2" body="${3:-}"
: "${GITHUB_REPOSITORY:?}" "${RUN_URL:?}"

existing="$(gh issue list --repo "$GITHUB_REPOSITORY" --state open --search "\"$title\" in:title" --json number,title \
  --jq "map(select(.title == \"$title\")) | .[0].number // empty")"

case "$status" in
  failure)
    if [ -n "$existing" ]; then
      gh issue comment "$existing" --repo "$GITHUB_REPOSITORY" --body "Still failing: $RUN_URL"$'\n\n'"$body"
    else
      gh issue create --repo "$GITHUB_REPOSITORY" --title "$title" --body "$body"$'\n\n'"Run: $RUN_URL"
    fi ;;
  success)
    if [ -n "$existing" ]; then
      gh issue close "$existing" --repo "$GITHUB_REPOSITORY" --comment "Passing again: $RUN_URL"
    fi ;;
  *)
    echo "usage: $0 <failure|success> <title> [<body>]" >&2
    exit 2 ;;
esac
