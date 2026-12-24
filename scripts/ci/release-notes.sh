#!/usr/bin/env bash
# Prints the release notes of <tag> from commit <commit>: the changes since the tag chosen by versions.sh notes-base.
# Lists only the PRs (or commits without a PR) that changed the contents of the package (app-changed.sh).
#
#   scripts/ci/release-notes.sh <tag> <commit> > notes.md
#
# RELEASE_DESCRIPTION (optional) goes at the top. Requires the full git history, GH_TOKEN and GITHUB_REPOSITORY.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

tag="${1:?tag}" commit="${2:?commit}"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo_url="https://github.com/$GITHUB_REPOSITORY"

base="$("$here/list-tags.sh" | "$here/versions.sh" notes-base "$tag")"
history="$(git log --first-parent --format='%H %s' "${base:+$base..}$commit")"

lines=""
while read -r sha subject; do
  [ -n "$sha" ] || continue
  # Compared with the first parent, because git diff-tree does not show the files of a merge commit.
  if git rev-parse -q --verify "$sha^1" > /dev/null; then files="$(git diff --name-only "$sha^1" "$sha")"
  else files="$(git ls-tree -r --name-only "$sha")"; fi
  [ "$(printf '%s\n' "$files" | "$here/app-changed.sh")" = "app=true" ] || continue
  pr="$(gh api "repos/$GITHUB_REPOSITORY/commits/$sha/pulls" \
    --jq '[.[] | select(.merged_at != null)][0] // empty | "\(.title) (#\(.number))"' || true)"
  lines+="- ${pr:-$subject}"$'\n'
done <<< "$history"

if [ -n "${RELEASE_DESCRIPTION:-}" ]; then printf '%s\n\n' "$RELEASE_DESCRIPTION"; fi
printf '## Changes%s\n\n%s\n' "${base:+ since $base}" "${lines:-No changes in the server itself.}"
if [ -n "$base" ]; then echo "[All changes]($repo_url/compare/$base...$tag)"; fi
cat <<'NOTES'

## Installation

If your version already has this command, run `ScrivenerMcp.exe update` in a terminal.
It installs versions from the `UpdateChannel` set in `appsettings.json`; `--channel rc` or `--channel dev` picks another channel once.
Otherwise extract the zip into the server folder. The archive does not contain `appsettings.json`, so an update does not overwrite your settings.
The exe is not signed, and Smart App Control in Windows 11 may block it. The checksum is in `SHA256SUMS.txt`.
NOTES
