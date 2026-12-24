#!/usr/bin/env bash
# Version numbers (docs/RELEASING.md). Three kinds of release, each under the tag v<version>:
#   stable  vX.Y.Z         manually (Actions → Release)
#   rc      vX.Y.Z-rc.N    manually (Actions → Release)
#   dev     vX.Y.Z-dev.N   automatically, in the nightly run (nightly.yml)
#
#   scripts/ci/versions.sh kind <version>
#       Prints stable, rc or dev. Code 1 for any other suffix and for text that is not a version.
#   <tags> | scripts/ci/versions.sh next-dev [<next version>]
#       Version of the next nightly build. X.Y.Z is the highest of: the last stable with patch + 1; the newest
#       rc or dev above it; the given next version, if higher than the stable. N is the highest existing N + 1.
#   <tags> | scripts/ci/versions.sh next-release <X.Y.Z> <stable|rc>
#       Version of a manual release: X.Y.Z or X.Y.Z-rc.N with the next free N. Code 1 with a message when the stable
#       X.Y.Z already exists or X.Y.Z is lower than the last stable.
#   <tags> | scripts/ci/versions.sh prune <tag>
#       Tags to delete after releasing <tag>: for a stable, every rc and dev not above it; for rc and dev, nothing.
#   <tags> | scripts/ci/versions.sh notes-base <tag>
#       Tag from which the release notes count: the previous release of the same kind and the same X.Y.Z or,
#       if there is none, the last lower stable. Empty means the history from the start of the project.
#
# <tags>: one per line on stdin, in any order.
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

# The highest of the X.Y.Z arguments (empty ones are skipped).
max_core() { printf '%s\n' "$@" | { grep -E "^${core_re}$" || true; } | sort -t. -k1,1n -k2,2n -k3,3n | tail -n 1; }

# Code 0 when $1 is higher than $2.
core_gt() { [ "$1" != "$2" ] && [ "$(max_core "$1" "$2")" = "$1" ]; }

next_dev() {
  local next="${1:-}" tags stable_max base rc_max candidates core n
  if [ -n "$next" ] && ! [[ "$next" =~ ^${core_re}$ ]]; then
    echo "next version '${next}' is not of the form X.Y.Z" >&2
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
    echo "'${1}' is not of the form X.Y.Z (three numbers without a suffix; the chosen kind adds -rc.N)" >&2
    return 1
  fi
  case "$want" in stable|rc) ;; *) echo "kind '${want}' is neither stable nor rc (dev builds come from the nightly run)" >&2; return 1 ;; esac
  tags="$(cat)"
  if grep -qxF "v$core" <<< "$tags"; then
    echo "version $core is already released as stable, give a higher one" >&2
    return 1
  fi
  stable_max="$(max_core $(printf '%s\n' "$tags" | grep -E "^v${core_re}$" | sed 's/^v//' || true))"
  if [ -n "$stable_max" ] && core_gt "$stable_max" "$core"; then
    echo "version $core is lower than the last stable $stable_max, give a higher one" >&2
    return 1
  fi
  if [ "$want" = stable ]; then echo "$core"; return 0; fi
  n="$(printf '%s\n' "$tags" | grep -E "^v${core//./\\.}-$want\.[0-9]+$" | sed -E 's/.*\.//' | sort -n | tail -n 1 || true)"
  echo "$core-$want.$(( ${n:-0} + 1 ))"
}

prune() {
  local tag="$1" new_kind new_core t k
  new_kind="$(kind "$tag")" || { echo "'${tag}' is not a stable, rc or dev tag" >&2; return 1; }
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
  want="$(kind "$tag")" || { echo "'${tag}' is not a stable, rc or dev tag" >&2; return 1; }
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
