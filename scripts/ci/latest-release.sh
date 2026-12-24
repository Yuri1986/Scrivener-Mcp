#!/usr/bin/env bash
# Wypisuje tag najnowszego opublikowanego wydania dowolnego rodzaju, a z --no-dev najnowszego stable lub rc.
# Bez wydań nie wypisuje nic. Wymaga GH_TOKEN i GITHUB_REPOSITORY.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

case "${1:-}" in
  "") skip='^$' ;;
  --no-dev) skip='-dev\\.[0-9]+$' ;;
  *) echo "użycie: $0 [--no-dev]" >&2; exit 2 ;;
esac

gh api "repos/$GITHUB_REPOSITORY/releases?per_page=100" \
  --jq "[.[] | select((.draft | not) and (.tag_name | test(\"$skip\") | not))] | sort_by(.published_at) | last // empty | .tag_name"
