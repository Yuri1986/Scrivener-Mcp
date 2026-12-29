# 0016 — Editing the text of the manuscript behind its own setting

- Date: 2026-12-29
- Status: the setting was decided by the author (2026-12-29); how the edit works was merged at the author's request the same day, before the manual test (`docs/MANUAL-TEST.md`, stage 8)

## Context

Until now the server never changed the content of a document in the Draft folder, whatever the settings. The author asked for editing the text itself, blocked by a separate option: also with writes on, the manuscript is not edited until that option is `true`.

## Decision

- `AllowManuscriptEdits`, off by default, is needed in addition to `AllowWrites`. Undoing an edit needs it too.
- One tool, `edit_manuscript`, replaces a passage that occurs once in a document of the Draft folder. It takes plain text.
- The edit is made inside the existing RTF: only the characters that differ are replaced. The document is not rebuilt from Markdown.
- `WritePolicy` allows this one operation, and compares the file before and after without its text. Any other difference is refused. All other operations stay refused for the manuscript.
- What would need a guess is refused with a message that says what to do instead.
- The text of the author's documents outside the Draft folder stays out of reach.

## Why

- The manuscript is the one thing in the project that cannot be recreated, so turning on synopses and notes must not open it.
- The Markdown the server reads has no fonts, colors, underline, comments or images. Writing it back would lose them without a word.
- The policy judges the file, not the tool, so a bug in the editor is stopped before anything is written.
- The author asked for the manuscript. Editing research documents can be added when it is needed; opening more than was asked for cannot be noticed as easily.

## Consequences

- Formatting cannot be changed, and an empty document cannot be filled.
- The policy's own check proves that every byte that is not text is the same before and after. It does not check where in the document the text changed or how many paragraphs there are; only the editor keeps those. A bug in the editor could therefore put text in the wrong place, but could not touch formatting, links, comments, footnotes or images.
- Some edits have to be made in parts, or in Scrivener: across a footnote anchor, in the structure of a list or a table.
- An older version of the server does not know the journal entries of these edits and skips them, so its `undo_last_change` would look at an earlier change. It still refuses when the files are newer than that change.
