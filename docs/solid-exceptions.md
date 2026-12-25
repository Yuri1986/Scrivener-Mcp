# SOLID exceptions

Every exception to SOLID needs the author's approval before the code is written (see `CLAUDE.md`). Each approved exception gets a row here and a code comment on the class that points to its row.

## Approved exceptions

| Date | Class | Principle | Reason | Approved by |
| --- | --- | --- | --- | --- |
| | *none yet* | | | |

## Known deviations

None. The deviations found in the review of 2026-12-25 (static classes with behaviour, dependencies created in place, flags and tuples in signatures, classes with several responsibilities) have all been changed to follow the rules. Don't add entries here: new code follows the rules, or gets an approved exception in the table above.

## What is not a deviation

These were looked at in the same review and left as they are, on purpose.

- **Objects that hold the state of one operation** are created where the operation starts, by the service that runs it or by a factory: `ChangePlan`, `ScrivxEditor`, `LinkedArticles`, `ArticleView`, `RtfReader`, and per project `ScrivenerProject`, `ChangeStore` and `FileWikiStore`. They are not services, so the container doesn't build them; the services they need are passed to them.
- **`File`, `Directory` and `Path`** are called directly. They are framework statics. Reading goes through `ISharedFileReader` and writing through `IFileWriter`, which is where Scrivener's open files and other programs' locks matter.
- **Private static helpers** that use no instance data stay static, because the analyzer (CA1822) requires it.
