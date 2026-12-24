#!/usr/bin/env bash
# Testy skryptów wydań i zgłoszeń z podstawionym gh, które czyta stan z plików i zapisuje wywołania.
set -euo pipefail

ci="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci"
root="$(mktemp -d)"
trap 'rm -rf "$root"' EXIT
failures=0

check() {
  if [ "$3" = "$2" ]; then echo "ok   $1"; else
    echo "FAIL $1: oczekiwano '$2', jest '$3'"; failures=$((failures + 1)); fi
}

mkdir -p "$root/bin" "$root/uploaded"
export FAKE="$root" GITHUB_REPOSITORY=o/r RUN_URL=https://run PATH="$root/bin:$PATH"
cat > "$root/bin/gh" <<'GH'
#!/usr/bin/env bash
set -euo pipefail
jq() { command jq "$@" | tr -d '\r'; } # jq w Windows kończy wiersze CRLF, a prawdziwy gh nie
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

state() { # tagi oddzielone spacjami, od najstarszego; wszystkie mają wydania
  printf '%s\n' $1 | jq -R 'select(. != "") | {ref: ("refs/tags/" + .)}' | jq -s . > "$root/tags.json"
  printf '%s\n' $1 | jq -R 'select(. != "")' | jq -s 'to_entries | map({tag_name: .value, draft: false, published_at: "2026-01-0\(.key + 1)"})' > "$root/releases.json"
  : > "$root/log"
}
calls() { grep -E "$1" "$root/log" | tr -d '\r' || true; }

app() { printf '%s\n' "$@" | "$ci/app-changed.sh"; }
check "app-changed: kod serwera" app=true "$(app README.md src/Scrivener.Core/IO/PathGuard.cs)"
check "app-changed: wersje pakietów" app=true "$(app Directory.Packages.props)"
check "app-changed: skrypt publikacji" app=true "$(app publish.ps1)"
check "app-changed: dokumentacja, testy i CI" app=false "$(app docs/FORMAT.md src/README.md tests/A.cs scripts/ci/versions.sh .github/workflows/nightly.yml)"
check "app-changed: nic" app=false "$(app "")"

state ""
check "latest-release: brak wydań" "" "$("$ci/latest-release.sh")"
state "v1.0.0 v1.1.0-rc.1 v1.1.0-dev.1"
check "latest-release: dowolne" v1.1.0-dev.1 "$("$ci/latest-release.sh")"
check "latest-release: bez dev" v1.1.0-rc.1 "$("$ci/latest-release.sh" --no-dev)"
check "list-tags: bez powtórzeń" 3 "$("$ci/list-tags.sh" | grep -c .)"

state "v1.0.0 v1.1.0-rc.1 v1.1.0-dev.1 v1.2.0-dev.1 v1.1.0"
"$ci/prune-releases.sh" v1.1.0 > /dev/null
check "prune: tylko zastąpione wydania" "release delete v1.1.0-dev.1 --repo o/r --yes release delete v1.1.0-rc.1 --repo o/r --yes" \
  "$(calls '^release delete' | tr '\n' ' ' | sed 's/ $//')"
check "prune: także ich tagi" 2 "$(calls '^api -X DELETE' | grep -c .)"

issue() { echo "$1" > "$root/issues.json"; : > "$root/log"; "$ci/report-issue.sh" "$2" "Nightly nie przechodzi" treść; calls '^issue (create|comment|close)' | head -n 1 | cut -d' ' -f1-3; }
open='[{"number": 7, "title": "Nightly nie przechodzi znowu"}, {"number": 12, "title": "Nightly nie przechodzi"}]'
check "report-issue: błąd otwiera zgłoszenie" "issue create --repo" "$(issue '[]' failure)"
check "report-issue: kolejny błąd dopisuje komentarz" "issue comment 12" "$(issue "$open" failure)"
check "report-issue: sukces zamyka" "issue close 12" "$(issue "$open" success)"
check "report-issue: sukces bez zgłoszenia nic nie robi" "" "$(issue '[]' success)"

# Wydanie z prawdziwego repozytorium git: jedna zmiana serwera i jedna dokumentacji po v1.0.0.
mkdir "$root/repo" && cd "$root/repo"
git init -q -b main
commit() { mkdir -p "$(dirname "$1")"; echo "$2" > "$1"; git add .; git -c user.name=t -c user.email=t@example.invalid commit -q -m "$2"; }
commit src/a.cs "Pierwsza wersja"
git tag v1.0.0
commit src/a.cs "Zmiana serwera"
commit README.md "Zmiana opisu"
package() { rm -rf "$root/dist" "$root/uploaded"; mkdir "$root/dist" "$root/uploaded"; echo zip > "$root/dist/ScrivenerMcp-$1-win-x64.zip"; }
publish() { "$ci/publish-release.sh" "$1" "$(git rev-parse HEAD)" "$root/dist" > "$root/out" 2>&1 && echo ok || echo failed; }

state "v1.0.0"
notes="$("$ci/release-notes.sh" v1.1.0-rc.1 HEAD)"
check "release-notes: zmiana serwera" 1 "$(grep -c '^- Zmiana serwera$' <<< "$notes")"
check "release-notes: bez dokumentacji i starszych zmian" 1 "$(grep -c '^- ' <<< "$notes")"
check "release-notes: opis na początku" "Opis" "$(RELEASE_DESCRIPTION=Opis "$ci/release-notes.sh" v1.1.0-rc.1 HEAD | head -n 1)"

package 1.1.0-rc.1
check "publish: rc" ok "$(publish 1.1.0-rc.1)"
check "publish: rc jest wydaniem wstępnym" 1 "$(calls '^release create v1.1.0-rc.1 .*--prerelease' | grep -c .)"
state "v1.0.0"; package 1.1.0
check "publish: stabilna" ok "$(publish 1.1.0)"
check "publish: stabilna nie jest wstępna" "" "$(calls "[-]-prerelease")"
state "v1.0.0"; package 1.0.0
check "publish: istniejący tag" failed "$(publish 1.0.0)"
package 1.1.0
check "publish: paczka innej wersji" failed "$(publish 1.2.0)"
check "publish: po odmowie nie ma wydania" "" "$(calls '^release create')"

[ "$failures" -eq 0 ] || exit 1
