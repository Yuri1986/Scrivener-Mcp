# 005 — Fixes after the code review of 1.0.0-rc.6

2026-12-29 · asked for by the author: fix all 29 findings (F-01 to F-29) of the review of `main` at 8729d09.

The findings go in three pull requests, one at a time, so that a change of behaviour is never hidden in a move of code.

## 1. Behaviour and safety (this pull request)

| Finding | Change |
| --- | --- |
| F-01, F-24 | One call-tool filter (`ToolRefusals`) turns a refusal into the tool's error result and logs the tool and the kind of refusal, never the message. `ToolGuard` and the second mapping in `UpdateTools` go. An `ArgumentException` is no longer shown to the client as a refusal. |
| F-02 | Backups, the mark of a change in progress and journal entries are written whole or not at all (`IDurableFiles`). A mark that cannot be read stops writes with a message that names the file. |
| F-03 | Every refusal of `WritePolicy` has a test that names its message, so a removed check fails a test. |
| F-13 | A restore is verified file by file before the backup is given up. Clean-up that fails does not hide the reason of the failure. |
| F-14 | A write to a wiki article is refused when the file is no longer the one the decision was made from. |
| F-16 | `Files/version.txt` is read through `ISharedFileReader`. |
| F-26 | A date in a custom field takes its time zone from the injected clock. |
| F-27 | The refusal of `edit_manuscript` quotes the replaced words with their spaces. |
| F-28 | Hardening: a Draft folder below the top level protects its content too; `docs.checksum` may only get the checksums of the files a change writes; every overload of `Console.Write(Line)`, `OpenStandardOutput` and `SetOut` is banned; ADR 0016 says what the policy's own check does not cover. |
| F-29 | Writes, rollbacks, recoveries and what they could not clean up are logged, without text. |

New for the author: `open_project` warns while a write that was cut short is not yet settled.

## 2. Structure, no behaviour change

F-05 to F-08, F-10 to F-12, F-15, F-17 to F-23 and F-25: logic out of tool classes, one home for the tool names, services out of
`Models`, explicit "no change" and result types, one home per fact, static methods moved to their owners, the composition root in one
place, the cycles between `Rtf` and `Text`.

Done differently from the review's proposal, and open for the author:

- F-06: the tool names have one home, `ToolNames` in `Scrivener.Core`, and the tools take their names from it. They did not leave Core,
  because the change journal stores the name of the tool and the refusals name the tool to use; moving them out means a change of the
  journal's content and a type for every refusal that gives a hint.
- F-08: the update factories return interfaces. The other interfaces that name service classes wait for F-09, which decides whether
  those interfaces stay at all.
- F-19: `CheckForUpdates` is still read from the configuration in `Program.cs`, because the list of tools is fixed before the container
  and its options exist.

Corner cases that now follow the one rule of their fact (no other behaviour changes):

- Names of labels, statuses, keywords and binder items are compared the same way everywhere: trimmed, in one Unicode form, ignoring case.
- A list number is one to nine digits everywhere.
- An edit of the manuscript drops control characters other than a tab, as writing a page always did.
- A message about an update names the channel by its name (`stable`, `rc`, `dev`), not by the text in the settings.
- A swap of the exe that fails and cannot put the files back reports both errors; before, the second replaced the first.

## 3. Layers and interfaces

- F-04, decided by the author: the code that writes a wiki file stays in `Scrivener.Core`. The rule in `CLAUDE.md` changes and ADR 0017
  says that Core knows the wiki file its write transaction covers.
- F-09: waits for the author's choice between removing the interfaces nobody substitutes and keeping them as an approved exception.
  Prepared for the first choice: 43 of 64 interfaces become plain classes, `CLAUDE.md` gets the measure ("An interface needs a reason"),
  ADR 0018 records it, and CA1822 is off under `src` so that a class without state keeps instance methods.

## Verification

- Container and CI on Windows: the unit, integration and end-to-end tests, and the format check.
- The author: nothing new in `docs/MANUAL-TEST.md` for part 1. The warning of `open_project` and the log can be looked at after a normal write.
