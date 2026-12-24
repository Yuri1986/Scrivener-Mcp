#!/usr/bin/env bash
# Tests of the release and issue scripts with a fake gh that reads its state from files and records the calls.
set -euo pipefail

ci="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci"
root="$(mktemp -d)"
trap 'rm -rf "$root"' EXIT
failures=0

check() {
  if [ "$3" = "$2" ]; then echo "ok   $1"; else
    echo "FAIL $1: expected '$2', got '$3'"; failures=$((failures + 1)); fi
}

mkdir -p "$root/bin" "$root/uploaded"
export FAKE="$root" GITHUB_REPOSITORY=o/r RUN_URL=https://run PATH="$root/bin:$PATH"
cat > "$root/bin/gh" <<'GH'
#!/usr/bin/env bash
set -euo pipefail
jq() { command jq "$@" | tr -d '\r'; } # jq on Windows ends lines with CRLF, the real gh does not
echo "$*" >> "$FAKE/log"
args=("$@")
filter=.
for ((i = 0; i < ${#args[@]}; i++)); do [ "${args[i]}" != --jq ] || filter="${args[i + 1]}"; done
case "$*" in
  "api -X DELETE "*) ;;
  api*/git/matching-refs/*) jq -r "$filter" "$FAKE/tags.json" ;;
  api*/releases*) jq -r "$filter" "$FAKE/releases.json" ;;
  api*/pulls*) echo '[]' | jq -r "$filter" ;;
  "issue list"*) jq -r "$filter" "$FAKE/issues.json" ;;
  "release create "*) for a in "$@"; do case "$a" in */dist/*) cp "$a" "$FAKE/uploaded/" ;; esac; done ;;
  "release download "*) mkdir -p "${args[-1]}"; cp "$FAKE/uploaded/"* "${args[-1]}/" ;;
esac
GH
chmod +x "$root/bin/gh"

state() { # tags separated by spaces, oldest first; all have releases
  printf '%s\n' $1 | jq -R 'select(. != "") | {ref: ("refs/tags/" + .)}' | jq -s . > "$root/tags.json"
  printf '%s\n' $1 | jq -R 'select(. != "")' | jq -s 'to_entries | map({tag_name: .value, draft: false, published_at: "2026-01-0\(.key + 1)"})' > "$root/releases.json"
  : > "$root/log"
}
calls() { grep -E "$1" "$root/log" | tr -d '\r' || true; }

app() { printf '%s\n' "$@" | "$ci/app-changed.sh"; }
check "app-changed: server code" app=true "$(app README.md src/Scrivener.Core/IO/PathGuard.cs)"
check "app-changed: package versions" app=true "$(app Directory.Packages.props)"
check "app-changed: publish script" app=true "$(app publish.ps1)"
check "app-changed: documentation, tests and CI" app=false "$(app docs/FORMAT.md src/README.md tests/A.cs scripts/ci/versions.sh .github/workflows/nightly.yml)"
check "app-changed: nothing" app=false "$(app "")"

state ""
check "latest-release: no releases" "" "$("$ci/latest-release.sh")"
state "v1.0.0 v1.1.0-rc.1 v1.1.0-dev.1"
check "latest-release: any kind" v1.1.0-dev.1 "$("$ci/latest-release.sh")"
check "latest-release: without dev" v1.1.0-rc.1 "$("$ci/latest-release.sh" --no-dev)"
check "list-tags: no duplicates" 3 "$("$ci/list-tags.sh" | grep -c .)"

state "v1.0.0 v1.1.0-rc.1 v1.1.0-dev.1 v1.2.0-dev.1 v1.1.0"
"$ci/prune-releases.sh" v1.1.0 > /dev/null
check "prune: only superseded releases" "release delete v1.1.0-dev.1 --repo o/r --yes release delete v1.1.0-rc.1 --repo o/r --yes" \
  "$(calls '^release delete' | tr '\n' ' ' | sed 's/ $//')"
check "prune: their tags too" 2 "$(calls '^api -X DELETE' | grep -c .)"

issue() { echo "$1" > "$root/issues.json"; : > "$root/log"; "$ci/report-issue.sh" "$2" "Nightly is failing" body; calls '^issue (create|comment|close)' | head -n 1 | cut -d' ' -f1-3; }
open='[{"number": 7, "title": "Nightly is failing again"}, {"number": 12, "title": "Nightly is failing"}]'
check "report-issue: a failure opens an issue" "issue create --repo" "$(issue '[]' failure)"
check "report-issue: another failure adds a comment" "issue comment 12" "$(issue "$open" failure)"
check "report-issue: success closes it" "issue close 12" "$(issue "$open" success)"
check "report-issue: success without an issue does nothing" "" "$(issue '[]' success)"

# A release from a real git repository: one server change and one documentation change after v1.0.0.
mkdir "$root/repo" && cd "$root/repo"
git init -q -b main
commit() { mkdir -p "$(dirname "$1")"; echo "$2" > "$1"; git add .; git -c user.name=t -c user.email=t@example.invalid commit -q -m "$2"; }
commit src/a.cs "First version"
git tag v1.0.0
commit src/a.cs "Server change"
commit README.md "Documentation change"
package() { rm -rf "$root/dist" "$root/uploaded"; mkdir "$root/dist" "$root/uploaded"; echo zip > "$root/dist/ScrivenerMcp-$1-win-x64.zip"; }
publish() { "$ci/publish-release.sh" "$1" "$(git rev-parse HEAD)" "$root/dist" > "$root/out" 2>&1 && echo ok || echo failed; }

state "v1.0.0"
notes="$("$ci/release-notes.sh" v1.1.0-rc.1 HEAD)"
check "release-notes: server change" 1 "$(grep -c '^- Server change$' <<< "$notes")"
check "release-notes: without documentation and older changes" 1 "$(grep -c '^- ' <<< "$notes")"
check "release-notes: description at the top" "Description" "$(RELEASE_DESCRIPTION=Description "$ci/release-notes.sh" v1.1.0-rc.1 HEAD | head -n 1)"

package 1.1.0-rc.1
check "publish: rc" ok "$(publish 1.1.0-rc.1)"
check "publish: rc is a prerelease" 1 "$(calls '^release create v1.1.0-rc.1 .*--prerelease' | grep -c .)"
state "v1.0.0"; package 1.1.0
check "publish: stable" ok "$(publish 1.1.0)"
check "publish: stable is not a prerelease" "" "$(calls "[-]-prerelease")"
state "v1.0.0"; package 1.0.0
check "publish: existing tag" failed "$(publish 1.0.0)"
package 1.1.0
check "publish: package of another version" failed "$(publish 1.2.0)"
check "publish: no release after a refusal" "" "$(calls '^release create')"

[ "$failures" -eq 0 ] || exit 1
