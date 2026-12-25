#!/usr/bin/env bash
# Watchdog for the daily scheduled runs (ADR 0010): when a workflow has had no scheduled run (run name
# "<Name> (scheduled)") in the last <hours> hours, it opens one issue; the first check that finds a scheduled run again
# closes it. A missing run can't report itself, so this is what notices a schedule that stopped firing (GitHub's cron
# turned off or dropped, or an external scheduler that stopped calling). An open issue isn't commented on again.
#
#   scripts/ci/scheduled-watchdog.sh <workflow file> <run name> <hours>
#
# Needs GH_TOKEN (actions: read, issues: write), GITHUB_REPOSITORY and RUN_URL. WATCHDOG_NOW (Unix seconds) replaces
# the current time in tests.
set -euo pipefail

workflow="$1" run_name="$2" hours="$3"
: "${GITHUB_REPOSITORY:?}" "${RUN_URL:?}"

now="${WATCHDOG_NOW:-$(date -u +%s)}"
since="$(date -u -d "@$((now - hours * 3600))" +%Y-%m-%dT%H:%M:%SZ)"
title="$run_name: no run for $hours hours"

# Any status counts: a run that started proves the schedule works; whether it passed is the run's own issue.
# The run name is the same whether GitHub's cron or an external scheduler (scheduled=true) started it.
count=$(gh api "repos/$GITHUB_REPOSITORY/actions/workflows/$workflow/runs?created=>=$since&per_page=100" \
  --jq "[.workflow_runs[] | select(.display_title == \"$run_name\")] | length")
existing=$(gh issue list --repo "$GITHUB_REPOSITORY" --state open --search "\"$title\" in:title" --json number,title \
  --jq "map(select(.title == \"$title\")) | .[0].number // empty")

if [ "${count:-0}" -gt 0 ]; then
  echo "$run_name: $count run(s) since $since."
  if [ -n "$existing" ]; then
    gh issue close "$existing" --repo "$GITHUB_REPOSITORY" --comment "A scheduled run started again (checked by $RUN_URL)."
  fi
  exit 0
fi

echo "::warning::$run_name: no run since $since."
if [ -n "$existing" ]; then
  echo "Issue #$existing is already open."
  exit 0
fi
runs="https://github.com/$GITHUB_REPOSITORY/actions/workflows/$workflow"
body="No \"$run_name\" run has started since $since (UTC). It should start every day (docs/RELEASING.md), so the schedule has stopped firing.

GitHub turns scheduled workflows off after 60 days without repository activity: open the workflow's page and enable it again. If an external scheduler starts the runs, check its request log: 401 or 403 means the token expired, 404 a wrong URL or workflow file, 422 a bad ref or input. Runs so far: $runs

Found by the watchdog: $RUN_URL. This issue closes itself after the next scheduled run starts."
gh issue create --repo "$GITHUB_REPOSITORY" --title "$title" --body "$body"
