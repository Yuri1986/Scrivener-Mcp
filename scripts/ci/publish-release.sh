#!/usr/bin/env bash
# Tworzy wydanie GitHub z paczki w katalogu <katalog>, a potem pobiera je z powrotem i sprawdza sumy kontrolne.
# Tag powstaje dopiero tutaj, na commicie, który przeszedł testy. Wersja z „-” jest wydaniem wstępnym.
#
#   scripts/ci/publish-release.sh <wersja> <commit> <katalog>
#
# Wymaga GH_TOKEN (contents: write), GITHUB_REPOSITORY i pełnej historii gita.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

version="${1:?wersja}" commit="${2:?commit}" dir="${3:?katalog}"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
tag="v$version" asset="ScrivenerMcp-$version-win-x64.zip"

"$here/versions.sh" kind "$version" > /dev/null || { echo "::error::Nieprawidłowa wersja: $version"; exit 1; }
if [ "$(ls -A "$dir")" != "$asset" ]; then
  echo "::error::W katalogu paczki powinien być tylko $asset, a jest: $(ls -A "$dir")"; exit 1
fi
tags="$("$here/list-tags.sh")"
if grep -qxF -- "$tag" <<< "$tags"; then
  echo "::error::$tag już istnieje. Uruchom przebieg ponownie, żeby dostać następny numer."; exit 1
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
(cd "$dir" && sha256sum -- "$asset" > SHA256SUMS.txt)
"$here/release-notes.sh" "$tag" "$commit" > "$work/notes.md"

options=()
case "$version" in *-*) options+=(--prerelease) ;; esac
gh release create "$tag" "$dir/$asset" "$dir/SHA256SUMS.txt" --repo "$GITHUB_REPOSITORY" --target "$commit" \
  --title "Scrivener MCP $version" --notes-file "$work/notes.md" "${options[@]}"

# To, co pobierze użytkownik, ma być tym, co przeszło testy.
gh release download "$tag" --repo "$GITHUB_REPOSITORY" --dir "$work/pobrane"
cmp "$dir/SHA256SUMS.txt" "$work/pobrane/SHA256SUMS.txt"
(cd "$work/pobrane" && sha256sum --check --strict SHA256SUMS.txt)
