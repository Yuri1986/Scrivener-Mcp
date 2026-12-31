# 0019 — The user guide is the GitHub wiki, written in docs/wiki

- Date: 2026-12-31
- Status: decided by the author (2026-12-31)

## Context

The repository is public, and its readers are authors who are often not programmers. The README had grown into a guide of 260 lines that mixed installation, settings, use, troubleshooting and development.

## Decision

- The whole user guide is the GitHub wiki. The README only says what the server can do and what it needs, and links there.
- The source of the wiki is `docs/wiki/`, one Markdown file per page. `wiki.yml` replaces the content of the wiki with it after every change on `main`.
- `scripts/ci/check-wiki-links.sh` checks the links of the pages and of the README in CI and before publishing. Links between pages are full wiki URLs, so they work in the wiki and in the repository.

## Why

- A page per subject, with a menu, is easier to find one's way in than one long file.
- Pages in the repository change in the same pull request as the behaviour they describe, with the same review and checks. The wiki's own repository has neither.

## Consequences

- An edit made in the wiki itself is overwritten by the next publication, so editing there is limited to collaborators.
- GitHub creates the wiki repository only after someone makes the first page in the browser. This was done on 2026-12-31.
- The guide describes `main`. A change that is not in a release yet appears in the wiki before users can have it, so say in the page from which version it works.
- `docs/WIKI-FORMAT.md` stays the contract for the format of the story wiki; the guide has the part an author needs.
