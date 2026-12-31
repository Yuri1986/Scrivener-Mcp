#!/usr/bin/env bash
# Tests scripts/ci/check-wiki-links.sh and scripts/ci/publish-wiki.sh on made-up pages and a local wiki repository.
# Run: scripts/tests/wiki.test.sh
set -euo pipefail

ci="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci"
root="$(mktemp -d)"
trap 'rm -rf "$root"' EXIT
failures=0
export GITHUB_REPOSITORY=Owner/repo GIT_CONFIG_GLOBAL="$root/gitconfig" GIT_CONFIG_NOSYSTEM=1
unset GITHUB_SHA
base=https://github.com/Owner/repo/wiki

check() {
  if [ "$2" = "$3" ]; then echo "ok   $1"; else
    echo "FAIL $1"
    echo "  expected: $2"
    echo "  actual:   $3"
    failures=$((failures + 1))
  fi
}

# Writes a correct wiki, to which a test then adds one mistake.
pages() {
  rm -rf "$root/docs"
  mkdir -p "$root/docs/wiki"
  printf '# Home\n\n[Setup](%s/Setup#step-1-get-it) and [example](https://example.com)\n' "$base" > "$root/docs/wiki/Home.md"
  printf '# Setup\r\n\r\n## Step 1: Get "it"\r\n' > "$root/docs/wiki/Setup.md"
  printf '[Home](%s)\n[Setup](%s/Setup)\n' "$base" "$base" > "$root/docs/wiki/_Sidebar.md"
  printf '[Guide](https://github.com/owner/repo/wiki/Setup) [License](LICENSE)\n' > "$root/docs/README.md"
}

links() { (cd "$root/docs" && "$ci/check-wiki-links.sh" wiki README.md 2>&1) && echo "exit 0" || echo "exit 1"; }

pages
check "links: correct pages" $'Links are fine: 6\nexit 0' "$(links)"
echo "[x]($base/Gone)" >> "$root/docs/wiki/Home.md"
check "links: missing page" $'wiki/Home.md: no such wiki page: '"$base/Gone"$'\nexit 1' "$(links)"

pages
echo "[x]($base/Setup#step-2)" >> "$root/docs/wiki/Home.md"
check "links: missing heading" $'wiki/Home.md: no such heading: '"$base/Setup#step-2"$'\nexit 1' "$(links)"

pages
echo '[x](Setup)' >> "$root/docs/wiki/Home.md"
check "links: not a full URL" $'wiki/Home.md: not a full URL: Setup\nexit 1' "$(links)"

pages
echo '# Extra' > "$root/docs/wiki/Extra.md"
check "links: page outside the sidebar" $'wiki/_Sidebar.md: does not list the page Extra\nexit 1' "$(links)"

pages
echo "[x]($base/Gone)" >> "$root/docs/README.md"
check "links: missing page in the README" "README.md: no such wiki page: $base/Gone"$'\nexit 1' "$(links)"

pages
printf '```\n[x](Setup)\n```\n`[y](Setup)`\n' >> "$root/docs/wiki/Home.md"
check "links: examples in code are not links" $'Links are fine: 6\nexit 0' "$(links)"

# Publishing: the wiki repository has a page made in the browser.
pages
git init --quiet --bare --initial-branch=master "$root/wiki.git"
git clone --quiet "$root/wiki.git" "$root/first" 2> /dev/null
echo "Work in progress" > "$root/first/Old.md"
git -C "$root/first" add .
git -C "$root/first" -c user.name=t -c user.email=t@example.com commit --quiet -m "First page"
git -C "$root/first" push --quiet origin HEAD

publish() { "$ci/publish-wiki.sh" "$root/docs/wiki" "$1" 2> /dev/null && echo "exit 0" || echo "exit 1"; }
commits() { git -C "$root/wiki.git" rev-list --count HEAD; }

check "publish: result" $'The wiki was published.\nexit 0' "$(publish "$root/wiki.git")"
check "publish: replaces everything" "Home.md Setup.md _Sidebar.md" "$(git -C "$root/wiki.git" ls-tree --name-only HEAD | xargs)"
check "publish: no personal data in the commit" "github-actions[bot] 41898282+github-actions[bot]@users.noreply.github.com" \
  "$(git -C "$root/wiki.git" log -1 --format='%an %ae')"
check "publish: nothing changed" $'The wiki is up to date.\nexit 0' "$(publish "$root/wiki.git")"
check "publish: no empty commit" 2 "$(commits)"
check "publish: no wiki repository" "exit 1" "$(publish "$root/none.git" | tail -1)"

[ "$failures" -eq 0 ] || { echo "$failures failed"; exit 1; }
echo "All passed."
