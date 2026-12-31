#!/usr/bin/env bash
# Replaces the content of the GitHub wiki with docs/wiki/ (ADR 0019). Commits only when something changed.
#
#   scripts/ci/publish-wiki.sh <wiki folder> <URL of the wiki repository>
#
# The wiki repository exists only after someone has created its first page in the browser.
set -euo pipefail

source="$(cd "${1:?wiki folder}" && pwd)" url="${2:?wiki repository}"
[ -f "$source/Home.md" ] || { echo "$source has no Home.md, so nothing was published."; exit 1; }

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
if ! git clone --quiet --depth 1 "$url" "$work/wiki"; then
  echo "Could not clone the wiki. Turn on Wikis in the repository settings and create the first page in the browser, then run this again."
  exit 1
fi

cd "$work/wiki"
git rm -r --quiet --ignore-unmatch .
cp -R "$source/." .
git add --all
if git diff --cached --quiet; then
  echo "The wiki is up to date."
  exit 0
fi

git -c user.name="github-actions[bot]" -c user.email="41898282+github-actions[bot]@users.noreply.github.com" \
  commit --quiet -m "Publish docs/wiki${GITHUB_SHA:+ from ${GITHUB_SHA:0:7}}"
git push --quiet origin HEAD
echo "The wiki was published."
