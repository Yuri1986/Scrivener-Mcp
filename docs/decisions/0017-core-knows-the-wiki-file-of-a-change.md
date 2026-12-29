# 0017 — Core knows the wiki file its write transaction covers

- Date: 2026-12-29
- Status: decided by the author (2026-12-29), after the code review of that day (finding F-04)

## Context

`CLAUDE.md` said that `Scrivener.Core` knows no wiki. The architecture test checks references between projects, and Core references no `Scrivener.Wiki`, so the test passed. The content of Core said something else: it holds the editor that plans a change of an article (`ArticleEditor`), the state of an exchange (`ArticleStates`, `WikiState`, the `scrivener:` block of `FrontMatter`), where a wiki file lies (`IWikiPaths`), the wiki operations of `WriteOperation` and the wiki rules of `WritePolicy`. An article is written by `ProjectWriter`, under a `wiki:` path, in the same change as the files of the project. `IWikiStore` only reads.

The review offered two ways out: say in the rule what the code does, or move this code to `Scrivener.Wiki` behind a neutral "second place to write" in Core. The author chose the first.

## Decision

- One change covers the files of the project and the wiki file it writes. `ProjectWriter` is the only writer of both.
- Core therefore knows the wiki as a file a change writes: where it lies, its link block and exchange state, the operations that write it and the rules of `WritePolicy` for them, and the editor that plans such a change.
- Core does not know the rest of the wiki: dialects and link syntaxes, reading and listing articles (`IWikiStore`), import and export, how an article looks in Scrivener, the state of a pair, and the decisions of pull, push and resolve. Those stay in `Scrivener.Wiki`.
- Core still references no `Scrivener.Wiki`. The architecture test keeps checking that.
- The code is not moved.

## Why

- A backup, the validation, the journal entry, the undo and the automatic restore work on one set of files. A pull or a push that fails half-way leaves neither side changed, and `undo_last_change` restores both. Two writers would need a protocol between them to give the same promise.
- `WritePolicy` judges every file of a change, also the wiki file. Inviolable rule 2 (the wiki is the source of truth, a push needs `confirm=true`) is enforced in the same place as rule 1, before anything is written.
- The neutral "second place to write" would have one implementation and would describe nothing but the wiki. The policy's rules for the wiki would come from outside the policy, which is the one class that must be read as a whole.

## Consequences

- A change to how an article is written can touch both projects.
- A store that is not a folder of files can be added for reading, by implementing `IWikiStore` and `IWikiStoreFactory`. Writing to it needs changes in Core (`ChangeFiles`, `ChangeStore`, `WritePolicy`).
- The folder map and the layer rule in `CLAUDE.md` say what of the wiki lives in Core, so the next review does not find the same gap.
