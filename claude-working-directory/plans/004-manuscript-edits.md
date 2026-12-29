# 004 — Editing the text of the manuscript

2026-12-29 · asked for by the author: the server should edit the text itself, behind a setting of its own. With writes on and that
setting missing or `false`, the manuscript is not edited.

## What changes

1. A setting `AllowManuscriptEdits`, off by default. It adds to `AllowWrites` and does not replace it: both must be `true`.
2. A tool `edit_manuscript(document, find, replace)`: replaces one passage of plain text in a document of the Draft folder.
3. The edit happens inside the existing RTF. Only the characters that differ are taken out and put in; every other byte stays.
   The document is never rebuilt from Markdown, because that would lose what Markdown cannot express.
4. `WritePolicy` gets the operation `EditManuscript`. It compares the file before and after without its plain text and refuses when
   anything else differs. Every other operation is still refused for the manuscript, also with the setting on.
5. Inviolable rule 1 in `CLAUDE.md`, the spec, the README and ADR 0016 describe the new rule.

## What stays as it is

- Backup, journal, `undo_last_change`, the refusal while `user.lock` exists, `docs.checksum` and `search.indexes`: the edit goes through `ProjectWriter`.
- The author's documents outside the Draft folder. No tool edits their text, whatever the settings.
- Wiki exchange never touches the manuscript.

## Refused rather than guessed

- The passage does not occur, or occurs more than once.
- The change would remove an image, all the text under a link, comment, footnote or annotation, or a paragraph style's boundary.
- The replaced words have more than one formatting, so it is unclear which one the new words should have.
- Adding or removing paragraphs in lists and tables; joining paragraphs with different layout.

## Verification

- Container and CI on Windows: the policy, the text of the fixture's scenes, RTF samples saved by Scrivener, undo to the same bytes, the tool over stdio.
- The author: a new stage in `docs/MANUAL-TEST.md`, because only Scrivener can show that it accepts the result.
