# 003 — Strikethrough and highlights

2026-12-26 · follows the manual test of 1.0.0-rc.3, where the author saved a sample of both in Scrivener. So far the server
showed `~~…~~` and `==…==` literally in Scrivener and did not see the formatting made there.

## What changes

1. `RtfReader` and `RtfDocument` read `\strike` and `\highlight` as `~~…~~` and `==…==`.
2. `MarkdownParser` and `RtfWriter` write both the way Scrivener does. The highlight color is that of the toolbar.
3. `ArticleView` keeps the marks around links when it restores the wiki syntax.
4. A document that shows the marks literally counts as in sync with a look that can be refreshed, like earlier changes of this kind.

## What stays as it is

- The text color and the color of a highlight have no counterpart in Markdown and are not carried over.
- Comparing snapshots and counting words use text without formatting.

## Verification

- Container and CI on Windows: reading the codes from the sample, round trips, links inside the marks, random articles.
- The author: `docs/MANUAL-TEST.md`, stage 7, part 4, step 7.
