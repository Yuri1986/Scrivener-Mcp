#!/usr/bin/env bash
# Creates a GitHub release from the package in <directory>, then downloads it back and verifies the checksums.
# The tag is created only here, on the commit that passed the tests. A version with "-" is a prerelease.
#
#   scripts/ci/publish-release.sh <version> <commit> <directory>
#
# Requires GH_TOKEN (contents: write), GITHUB_REPOSITORY and the full git history.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

version="${1:?version}" commit="${2:?commit}" dir="${3:?directory}"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
tag="v$version" asset="ScrivenerMcp-$version-win-x64.zip"

"$here/versions.sh" kind "$version" > /dev/null || { echo "::error::Invalid version: $version"; exit 1; }
if [ "$(ls -A "$dir")" != "$asset" ]; then
  echo "::error::The package directory should contain only $asset, but it has: $(ls -A "$dir")"; exit 1
fi
tags="$("$here/list-tags.sh")"
if grep -qxF -- "$tag" <<< "$tags"; then
  echo "::error::$tag already exists. Run the workflow again to get the next number."; exit 1
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
(cd "$dir" && sha256sum -- "$asset" > SHA256SUMS.txt)
"$here/release-notes.sh" "$tag" "$commit" > "$work/notes.md"

options=()
case "$version" in *-*) options+=(--prerelease) ;; esac
gh release create "$tag" "$dir/$asset" "$dir/SHA256SUMS.txt" --repo "$GITHUB_REPOSITORY" --target "$commit" \
  --title "Scrivener MCP $version" --notes-file "$work/notes.md" "${options[@]}"

# What users download must be what passed the tests.
gh release download "$tag" --repo "$GITHUB_REPOSITORY" --dir "$work/downloaded"
cmp "$dir/SHA256SUMS.txt" "$work/downloaded/SHA256SUMS.txt"
(cd "$work/downloaded" && sha256sum --check --strict SHA256SUMS.txt)
