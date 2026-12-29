# 004 — Editing the text of the manuscript: report

2026-12-29 · plan: `plans/004-manuscript-edits.md` · decision: `docs/decisions/0016-manuscript-edits.md`

- Done as planned: `AllowManuscriptEdits`, `edit_manuscript`, the new rules in `WritePolicy`.
- `RtfTextMapReader` reads the text together with its place in the file. An edit is made only when it agrees with `RtfDocumentReader`, before and after.
  The meaning of RTF words and Scrivener's markers moved to `RtfVocabulary`, which both use.
- A new paragraph gets the same gap as the others in the document (an empty paragraph or a tab), and stays outside a footnote or heading that ends the previous one.
- Verified in the container: every word of every RTF file in the fixtures replaced in turn, random passages across paragraphs, lists, tables and links,
  undo to the same bytes, the tool over stdio with and without the setting.
- Open: the author's manual test (`docs/MANUAL-TEST.md`, stage 8). Only it can show that Scrivener accepts a paragraph added this way.
