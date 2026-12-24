#!/usr/bin/env bash
# Wypisuje tagi v* oraz tagi wydań, po jednym w wierszu. Liczą się oba źródła, więc numer nie wróci,
# dopóki istnieje tag albo wydanie. Wymaga GH_TOKEN i GITHUB_REPOSITORY.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

{
  gh api --paginate "repos/$GITHUB_REPOSITORY/git/matching-refs/tags/v" --jq '.[].ref | sub("^refs/tags/"; "")'
  gh api --paginate "repos/$GITHUB_REPOSITORY/releases?per_page=100" --jq '.[] | select(.draft | not) | .tag_name'
} | sort -u
