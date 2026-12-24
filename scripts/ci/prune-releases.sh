#!/usr/bin/env bash
# After the stable release <tag>, deletes the rc and dev releases and tags it supersedes (versions.sh prune).
# An rc or dev release deletes nothing, and stable releases always stay.
#
#   scripts/ci/prune-releases.sh <tag>
#
# Requires GH_TOKEN (contents: write) and GITHUB_REPOSITORY.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

tag="${1:?tag}"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
tags="$(gh api --paginate "repos/$GITHUB_REPOSITORY/git/matching-refs/tags/v" --jq '.[].ref | sub("^refs/tags/"; "")')"
releases="$(gh api --paginate "repos/$GITHUB_REPOSITORY/releases?per_page=100" --jq '.[].tag_name')"
doomed="$(printf '%s\n%s\n' "$tags" "$releases" | sort -u | "$here/versions.sh" prune "$tag")"

while read -r old; do
  [ -n "$old" ] || continue
  if grep -qxF -- "$old" <<< "$releases"; then gh release delete "$old" --repo "$GITHUB_REPOSITORY" --yes; fi
  if grep -qxF -- "$old" <<< "$tags"; then
    gh api -X DELETE "repos/$GITHUB_REPOSITORY/git/refs/tags/$old" > /dev/null
  fi
  echo "Deleted $old"
done <<< "$doomed"
