# 0015 — The author chooses a side for each difference

- Date: 2026-12-25
- Status: decided by the author (2026-12-25)

## Context

When a document and its wiki article had both changed, the server saved the version from Scrivener as a `.conflict-` file in the wiki, and the only way out was to keep one whole side. The manual test showed two problems: sometimes the wiki is current and sometimes Scrivener, within one article, and the author had to delete the copy, because the server never deletes articles.

## Decision

- `resolve_differences` lists numbered differences with both versions and the side that changed. Claude asks the author about each and never chooses.
- The choices carry the version of the list. The server refuses them when a number is missing or either side has changed since.
- The common version is written to both sides in one transaction, with a backup, a journal entry and undo.
- The server no longer creates `.conflict-` files.

## Why

- The list shows both versions and nothing is overwritten before the choice, so a copy adds nothing. After the choice, the backup holds both earlier versions.
- Without copies, the rule that the server never deletes articles needs no exception.

## Consequences

- The wiki stays the source of truth for a one-sided change: a pull is routine and a push needs `confirm=true`. In a conflict neither side is right by default.
- `WriteOperation.SaveWikiConflict` stays only so that older journals can be read; `WritePolicy` refuses it.
