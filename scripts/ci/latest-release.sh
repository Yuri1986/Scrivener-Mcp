#!/usr/bin/env bash
# Prints the tag of the newest published release of any kind or, with --no-dev, of the newest stable or rc.
# Prints nothing when there are no releases. Requires GH_TOKEN and GITHUB_REPOSITORY.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

case "${1:-}" in
  "") skip='^$' ;;
  --no-dev) skip='-dev\\.[0-9]+$' ;;
  *) echo "usage: $0 [--no-dev]" >&2; exit 2 ;;
esac

gh api "repos/$GITHUB_REPOSITORY/releases?per_page=100" \
  --jq "[.[] | select((.draft | not) and (.tag_name | test(\"$skip\") | not))] | sort_by(.published_at) | last // empty | .tag_name"
