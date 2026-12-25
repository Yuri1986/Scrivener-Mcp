# SOLID exceptions

Every exception to SOLID needs the author's approval before the code is written (see `CLAUDE.md`). Each approved exception gets a row here and a code comment on the class that points to its row.

## Approved exceptions

| Date | Class | Principle | Reason | Approved by |
| --- | --- | --- | --- | --- |
| | *none yet* | | | |

## Known deviations

The code below was written before the rules in `CLAUDE.md` were adopted (2026-12-25). It is neither approved nor a model for new code. Each entry stays here until it is either changed to follow the rule or moved to the table above with the author's approval. Don't add entries: new code follows the rules.

### Dependencies created in place

| Class | What it creates | What following the rule would take |
| --- | --- | --- |
| `ProjectWriter` | a `ChangeJournal` per backup directory | An injected journal factory. |

### Classes with more than one responsibility

| Class | Responsibilities |
| --- | --- |
| `ProjectEditor` (about 600 lines) | synopses, notes, metadata, pages and article import |
| `ProjectWriter` (about 500 lines) | the write transaction, backups, the journal's location, undo and recovery after an interrupted write |
