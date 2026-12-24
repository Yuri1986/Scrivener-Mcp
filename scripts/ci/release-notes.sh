#!/usr/bin/env bash
# Wypisuje informacje o wydaniu <tag> z commita <commit>: zmiany od tagu wybranego przez versions.sh notes-base.
# Wymienia tylko PR-y (albo commity bez PR), które zmieniły zawartość paczki (app-changed.sh).
#
#   scripts/ci/release-notes.sh <tag> <commit> > notes.md
#
# RELEASE_DESCRIPTION (opcjonalnie) trafia na początek. Wymaga pełnej historii gita, GH_TOKEN i GITHUB_REPOSITORY.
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
  # Porównanie z pierwszym rodzicem, bo git diff-tree nie pokazuje plików merge commita.
  if git rev-parse -q --verify "$sha^1" > /dev/null; then files="$(git diff --name-only "$sha^1" "$sha")"
  else files="$(git ls-tree -r --name-only "$sha")"; fi
  [ "$(printf '%s\n' "$files" | "$here/app-changed.sh")" = "app=true" ] || continue
  pr="$(gh api "repos/$GITHUB_REPOSITORY/commits/$sha/pulls" \
    --jq '[.[] | select(.merged_at != null)][0] // empty | "\(.title) (#\(.number))"' || true)"
  lines+="- ${pr:-$subject}"$'\n'
done <<< "$history"

if [ -n "${RELEASE_DESCRIPTION:-}" ]; then printf '%s\n\n' "$RELEASE_DESCRIPTION"; fi
printf '## Zmiany%s\n\n%s\n' "${base:+ od $base}" "${lines:-Bez zmian w samym serwerze.}"
if [ -n "$base" ]; then echo "[Wszystkie zmiany]($repo_url/compare/$base...$tag)"; fi
cat <<'NOTES'

## Instalacja

Jeśli masz już wersję z tą komendą, uruchom w terminalu `ScrivenerMcp.exe update`.
Komenda instaluje wersje z kanału `UpdateChannel` w `appsettings.json`; jednorazowo inny kanał podaje `--channel rc` albo `--channel dev`.
W przeciwnym razie rozpakuj zip do katalogu serwera. Archiwum nie zawiera `appsettings.json`, więc aktualizacja nie nadpisze ustawień.
Exe nie jest podpisany i Smart App Control w Windows 11 może go zablokować. Sumę kontrolną zawiera `SHA256SUMS.txt`.
NOTES
