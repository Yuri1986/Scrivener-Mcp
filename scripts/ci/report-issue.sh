#!/usr/bin/env bash
# Jedno zgłoszenie (issue) na każdą okresową kontrolę: przy błędzie otwiera je albo dopisuje komentarz do otwartego,
# a gdy kontrola znów przechodzi, zamyka je. Zgłoszenie rozpoznaje po dokładnym tytule.
#
#   scripts/ci/report-issue.sh <failure|success> <tytuł> [<treść>]
#
# Wymaga GH_TOKEN (issues: write), GITHUB_REPOSITORY i RUN_URL.
set -euo pipefail

status="$1" title="$2" body="${3:-}"
: "${GITHUB_REPOSITORY:?}" "${RUN_URL:?}"

existing="$(gh issue list --repo "$GITHUB_REPOSITORY" --state open --search "\"$title\" in:title" --json number,title \
  --jq "map(select(.title == \"$title\")) | .[0].number // empty")"

case "$status" in
  failure)
    if [ -n "$existing" ]; then
      gh issue comment "$existing" --repo "$GITHUB_REPOSITORY" --body "Nadal nie przechodzi: $RUN_URL"$'\n\n'"$body"
    else
      gh issue create --repo "$GITHUB_REPOSITORY" --title "$title" --body "$body"$'\n\n'"Przebieg: $RUN_URL"
    fi ;;
  success)
    if [ -n "$existing" ]; then
      gh issue close "$existing" --repo "$GITHUB_REPOSITORY" --comment "Znów przechodzi: $RUN_URL"
    fi ;;
  *)
    echo "użycie: $0 <failure|success> <tytuł> [<treść>]" >&2
    exit 2 ;;
esac
