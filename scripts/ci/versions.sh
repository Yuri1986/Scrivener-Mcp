#!/usr/bin/env bash
# Numery wersji (docs/RELEASING.md). Trzy rodzaje wydań, każde pod tagiem v<wersja>:
#   stable  vX.Y.Z         ręcznie (Actions → Release)
#   rc      vX.Y.Z-rc.N    ręcznie (Actions → Release)
#   dev     vX.Y.Z-dev.N   automatycznie, w przebiegu nocnym (nightly.yml)
#
#   scripts/ci/versions.sh kind <wersja>
#       Wypisuje stable, rc albo dev. Kod 1 dla innego sufiksu i dla tekstu, który nie jest wersją.
#   <tagi> | scripts/ci/versions.sh next-dev [<następna wersja>]
#       Wersja następnego buildu nocnego. X.Y.Z to najwyższa z: ostatnia stabilna z numerem poprawki + 1; najnowsze
#       rc lub dev powyżej niej; podana następna wersja, jeśli jest wyższa niż stabilna. N to najwyższe istniejące N + 1.
#   <tagi> | scripts/ci/versions.sh next-release <X.Y.Z> <stable|rc>
#       Wersja ręcznego wydania: X.Y.Z albo X.Y.Z-rc.N z następnym wolnym N. Kod 1 z komunikatem, gdy stabilna X.Y.Z
#       już istnieje albo X.Y.Z jest niższa niż ostatnia stabilna.
#   <tagi> | scripts/ci/versions.sh prune <tag>
#       Tagi do usunięcia po wydaniu <tag>: dla stabilnej wszystkie rc i dev nie wyższe od niej, dla rc i dev nic.
#   <tagi> | scripts/ci/versions.sh notes-base <tag>
#       Tag, od którego liczą się informacje o wydaniu: poprzednie wydanie tego samego rodzaju i tej samej X.Y.Z,
#       a gdy go nie ma, ostatnia niższa stabilna. Pusto oznacza historię od początku projektu.
#
# <tagi>: po jednym w wierszu na stdin, w dowolnej kolejności.
set -euo pipefail

core_re='[0-9]+\.[0-9]+\.[0-9]+'

kind() {
  local v="${1#v}"
  if [[ "$v" =~ ^${core_re}$ ]]; then echo stable
  elif [[ "$v" =~ ^${core_re}-rc\.[0-9]+$ ]]; then echo rc
  elif [[ "$v" =~ ^${core_re}-dev\.[0-9]+$ ]]; then echo dev
  else return 1
  fi
}

core_of() { local v="${1#v}"; echo "${v%%-*}"; }

# Najwyższy z argumentów X.Y.Z (puste są pomijane).
max_core() { printf '%s\n' "$@" | { grep -E "^${core_re}$" || true; } | sort -t. -k1,1n -k2,2n -k3,3n | tail -n 1; }

# Kod 0, gdy $1 jest wyższe niż $2.
core_gt() { [ "$1" != "$2" ] && [ "$(max_core "$1" "$2")" = "$1" ]; }

next_dev() {
  local next="${1:-}" tags stable_max base rc_max candidates core n
  if [ -n "$next" ] && ! [[ "$next" =~ ^${core_re}$ ]]; then
    echo "następna wersja „${next}” nie ma postaci X.Y.Z" >&2
    return 1
  fi
  tags="$(cat)"
  stable_max="$(max_core 0.0.0 $(printf '%s\n' "$tags" | grep -E "^v${core_re}$" | sed 's/^v//' || true))"
  IFS=. read -r major minor patch <<< "$stable_max"
  base="$major.$minor.$((patch + 1))"
  candidates=("$base")
  rc_max="$(max_core $(printf '%s\n' "$tags" | grep -E "^v${core_re}-(rc|dev)\.[0-9]+$" | sed -E 's/^v([^-]+)-.*/\1/' || true))"
  if [ -n "$rc_max" ] && core_gt "$rc_max" "$stable_max"; then candidates+=("$rc_max"); fi
  if [ -n "$next" ] && core_gt "$next" "$stable_max"; then candidates+=("$next"); fi
  core="$(max_core "${candidates[@]}")"
  n="$(printf '%s\n' "$tags" | grep -E "^v${core//./\\.}-dev\.[0-9]+$" | sed -E 's/.*-dev\.//' | sort -n | tail -n 1 || true)"
  echo "$core-dev.$(( ${n:-0} + 1 ))"
}

next_release() {
  local core="${1#v}" want="$2" tags stable_max n
  if ! [[ "$core" =~ ^${core_re}$ ]]; then
    echo "„${1}” nie ma postaci X.Y.Z (trzy liczby bez sufiksu; -rc.N doda wybrany rodzaj)" >&2
    return 1
  fi
  case "$want" in stable|rc) ;; *) echo "rodzaj „${want}” to nie stable ani rc (dev powstają w przebiegu nocnym)" >&2; return 1 ;; esac
  tags="$(cat)"
  if grep -qxF "v$core" <<< "$tags"; then
    echo "wersja $core jest już wydana jako stabilna, podaj wyższą" >&2
    return 1
  fi
  stable_max="$(max_core $(printf '%s\n' "$tags" | grep -E "^v${core_re}$" | sed 's/^v//' || true))"
  if [ -n "$stable_max" ] && core_gt "$stable_max" "$core"; then
    echo "wersja $core jest niższa niż ostatnia stabilna $stable_max, podaj wyższą" >&2
    return 1
  fi
  if [ "$want" = stable ]; then echo "$core"; return 0; fi
  n="$(printf '%s\n' "$tags" | grep -E "^v${core//./\\.}-$want\.[0-9]+$" | sed -E 's/.*\.//' | sort -n | tail -n 1 || true)"
  echo "$core-$want.$(( ${n:-0} + 1 ))"
}

prune() {
  local tag="$1" new_kind new_core t k
  new_kind="$(kind "$tag")" || { echo "„${tag}” nie jest tagiem stable, rc ani dev" >&2; return 1; }
  new_core="$(core_of "$tag")"
  while read -r t; do
    [ -z "$t" ] || [ "$t" = "$tag" ] && continue
    [[ "$t" == v* ]] || continue
    k="$(kind "$t")" || continue
    case "$new_kind" in
      dev|rc) ;;
      stable)
        if [ "$k" != stable ] && ! core_gt "$(core_of "$t")" "$new_core"; then echo "$t"; fi ;;
    esac
  done
  return 0
}

notes_base() {
  local tag="$1" want core n t k best_n="" stable_max=""
  want="$(kind "$tag")" || { echo "„${tag}” nie jest tagiem stable, rc ani dev" >&2; return 1; }
  core="$(core_of "$tag")"
  n="${tag##*.}"
  while read -r t; do
    [[ "$t" == v* ]] || continue
    k="$(kind "$t")" || continue
    if [ "$want" != stable ] && [ "$k" = "$want" ] && [ "$(core_of "$t")" = "$core" ] && [ "${t##*.}" -lt "$n" ]; then
      if [ -z "$best_n" ] || [ "${t##*.}" -gt "$best_n" ]; then best_n="${t##*.}"; fi
    fi
    if [ "$k" = stable ] && core_gt "$core" "$(core_of "$t")"; then stable_max="$(max_core "$stable_max" "$(core_of "$t")")"; fi
  done
  if [ -n "$best_n" ]; then echo "v$core-$want.$best_n"
  elif [ -n "$stable_max" ]; then echo "v$stable_max"
  fi
  return 0
}

case "${1:-}" in
  kind) kind "${2:?version}" ;;
  next-dev) shift; next_dev "${1:-}" ;;
  next-release) next_release "${2:?X.Y.Z}" "${3:?kind}" ;;
  prune) prune "${2:?tag}" ;;
  notes-base) notes_base "${2:?tag}" ;;
  *) echo "usage: versions.sh kind <version> | next-dev [<next>] | next-release <X.Y.Z> <kind> | prune <tag> | notes-base <tag>" >&2; exit 2 ;;
esac
