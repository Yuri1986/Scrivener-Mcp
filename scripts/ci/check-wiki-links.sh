#!/usr/bin/env bash
# Checks the links of the user wiki, whose source is docs/wiki/ (ADR 0019), before the pages are published:
#   - a link to a wiki page is a full URL, and the page exists;
#   - its #anchor is a heading of that page;
#   - the sidebar lists every page.
# README.md is checked for the same dead links, because it sends its readers to the wiki.
#
#   scripts/ci/check-wiki-links.sh [<wiki folder>] [<other file>...]     default: docs/wiki README.md
#
# Requires GITHUB_REPOSITORY (owner/name). Prints every problem and fails when there is any.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

[ $# -gt 0 ] || set -- docs/wiki README.md
wiki="$1"
shift
[ -f "$wiki/Home.md" ] || { echo "$wiki has no Home.md"; exit 1; }

awk -v base="https://github.com/$GITHUB_REPOSITORY/wiki" '
  function problem(text) { print file ": " text; failed = 1 }

  # The anchor GitHub gives a heading: lower case, without punctuation, hyphens for spaces.
  function anchor(heading) {
    sub(/^#+[ \t]+/, "", heading)
    heading = tolower(heading)
    gsub(/[^a-z0-9 _-]/, "", heading)
    gsub(/ /, "-", heading)
    return heading
  }

  FNR == 1 {
    file = FILENAME
    name = file
    sub(/^.*\//, "", name)
    sub(/\.md$/, "", name)
    in_wiki = index(file, wiki "/") == 1
    if (in_wiki) pages[name] = 1
    fenced = 0
  }
  { sub(/\r$/, "") }
  /^[ \t]*```/ { fenced = !fenced; next }
  fenced { next }
  in_wiki && /^#+[ \t]/ { anchors[name "#" anchor($0)] = 1 }
  {
    line = $0
    gsub(/`[^`]*`/, "", line)
    while (match(line, /\]\([^)]*\)/)) {
      links++
      source[links] = file
      from_wiki[links] = in_wiki
      target[links] = substr(line, RSTART + 2, RLENGTH - 3)
      line = substr(line, RSTART + RLENGTH)
    }
  }

  END {
    for (i = 1; i <= links; i++) {
      file = source[i]
      url = target[i]
      if (tolower(substr(url, 1, length(base))) != tolower(base)) {
        if (from_wiki[i] && url !~ /^https?:\/\//) problem("not a full URL: " url)
        continue
      }
      rest = substr(url, length(base) + 1)
      if (rest !~ /^($|[\/#])/) continue
      sub(/^\//, "", rest)
      page = rest
      sub(/#.*$/, "", page)
      if (page == "") page = "Home"
      if (!(page in pages) || page ~ /^_/) { problem("no such wiki page: " url); continue }
      if (file ~ /_Sidebar\.md$/) listed[page] = 1
      if (rest ~ /#/) {
        sub(/^[^#]*#/, "", rest)
        if (!((page "#" rest) in anchors)) problem("no such heading: " url)
      }
    }
    file = wiki "/_Sidebar.md"
    for (page in pages) if (page !~ /^_/ && !(page in listed)) problem("does not list the page " page)
    if (failed) exit 1
    print "Links are fine: " links
  }
' wiki="$wiki" "$wiki"/*.md "$@"
