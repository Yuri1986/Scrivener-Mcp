# 003 — Strikethrough and highlights: report

2026-12-26 · plan: `plans/003-strikethrough-and-highlights.md`

- Done as planned. The codes come from the author's sample saved by Scrivener; `docs/FORMAT.md` records them, and that PNG images survive
  Scrivener's own save.
- When the text itself contains `~~` or `==`, or starts or ends with that character, reading drops the mark, because it would be read back differently.
- A pull turns highlights of another color yellow.
- Manual test of 1.0.0-rc.4 (stage 7, part 4, step 7): Scrivener shows both as expected. It found that a push split one mark around a link and the
  text after it into two; fixed after that version.
