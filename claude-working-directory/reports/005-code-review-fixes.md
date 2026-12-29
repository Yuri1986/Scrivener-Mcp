# 005 — Fixes for the code review: report

2026-12-29 · plan: `plans/005-code-review-fixes.md` · decisions: `docs/decisions/0017-core-knows-the-wiki-file-of-a-change.md`,
`docs/decisions/0018-services-keep-their-interfaces.md` · pull requests #39, #40, #41 and the one with this report

- All 29 findings of the review of `main` at 8729d09 are handled: behaviour and safety in #39, structure in #40, the layer rule in #41.
  F-09 is closed by a decision, not by a change: the author keeps the interfaces (ADR 0018).
- What changed for the author: refusals no longer reach the log with their text; a cut-short mark of a change stops writes with a message
  that says what to do, and `open_project` warns about it; a write to an article is refused when the file changed since it was read; a swap
  of the exe that cannot be undone reports both errors. Tools, their names, parameters and results are otherwise as they were.
- Done differently from the review's proposals:
  - F-06: the tool names got one home (`ToolNames` in Core) instead of leaving Core, because the change journal stores them.
  - F-17: the static methods moved to their owners; no new category of allowed statics was added to the rules.
  - F-19: `CheckForUpdates` is still read from the configuration in `Program.cs`, because the list of tools is fixed before the container exists.
  - F-08: only the update factories return interfaces. The other interfaces that name classes stay, because those classes are objects of
    one project or one operation (`docs/solid-exceptions.md`).
- New rules: Core knows the wiki file a change writes (ADR 0017); an interface with one implementation stays, and a new service without
  state needs one (ADR 0018); `Text` names nothing of `Rtf` or `Markdown`, and `Rtf` nothing of `Markdown` (architecture test).
- Tried and dropped: removing the 43 interfaces nobody substitutes (closed draft #42). It built and passed every test, but needed CA1822
  off under `src`.
- Verified in the container and by CI on Windows for every pull request: build with zero warnings, the format check, the unit, integration
  and end-to-end tests. New tests: every refusal of `WritePolicy` by its message, the damaged mark of a change, a failed restore, a failed swap
  of the exe, the services taken out of the tool classes, the update channel.
- Open: nothing new in `docs/MANUAL-TEST.md`. One ordinary write with `undo_last_change`, and `ScrivenerMcp.exe update --check` after the
  next release, exercise the changed write path and start-up on the author's computer.
- Outside this work, as the review said: behaviour that only Windows shows, `.github/`, `scripts/`, and most tests outside `Writing` were
  not reviewed.
