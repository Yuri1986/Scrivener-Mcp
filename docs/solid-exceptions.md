# SOLID exceptions

Every exception to SOLID needs the author's approval before the code is written (see `CLAUDE.md`). Each approved exception gets a row here and a code comment on the class that points to its row.

## Approved exceptions

| Date | Class | Principle | Reason | Approved by |
| --- | --- | --- | --- | --- |
| | *none yet* | | | |

## Known deviations

None. The deviations found in the reviews of 2026-12-25 and 2026-12-29 (static classes and static methods with behaviour, dependencies created in place, flags, tuples and text codes in signatures, results told apart by their text or by an exception, services in `Models`, classes with several responsibilities) have all been changed to follow the rules. Don't add entries here: new code follows the rules, or gets an approved exception in the table above.

## What is not a deviation

These were looked at in the same review and left as they are, on purpose.

- **Objects that hold the state of one operation** are created where the operation starts, by the service that runs it or by a factory: `ChangePlan`, `ScrivxEditor`, `LinkedArticles`, `ArticleView`, `ArticleFile`, `RtfReader`, `RtfTextMapReader`, `RtfTextView`, `RtfPatchPlanner`, `RunBuilder`, and per project `ScrivenerProject` with its `ProjectSnapshots`, `ChangeStore` with its `ChangeJournal`, and `FileWikiStore`. The same holds for `Updater` and `UpdateInstaller`, which their factories create for one set of settings and one exe. They are not services, so the container doesn't build them; the services they need are passed to them.
- **`Path`** is called directly: it works on text and touches no file. The file system itself is reached through the injected `IFileSystem`, and `File`, `Directory`, `FileInfo` and `DirectoryInfo` are banned in `src` (ADR 0014). Reading content still goes through `ISharedFileReader` and writing through `IFileWriter`, which is where Scrivener's open files and other programs' locks matter.
- **`FileStream`** is created directly where a handle is the point: the shared read (`SharedFileReader`), the atomic write (`AtomicFileWriter`), the server's own records (`DurableFiles`: backups, the mark of a change in progress, the journal), the lock file of the change store, and the download and the lock of an update (`UpdateInstaller`).
- **Private static helpers** that use no instance data stay static, because the analyzer (CA1822) requires it.
- **Interfaces with one implementation** and no substitute in the tests stay (ADR 0018). The review of 2026-12-29 counted 43 of them among 64 and proposed to remove them; the author decided to keep them.
- **Interfaces that name classes in their signatures** (`IEditPlans`, `IPageWriter`, `IChangeStoreFactory`, `IArticleStates`, `IChangeFiles`, `IProjectLoader`, `IIntegrityCheck`) stay as they are. The classes they name are the objects of one project or one operation from the first point of this list, not services of the container. Where a substitute is needed, the interface returns an interface (`IUpdaterFactory`, `IUpdateInstallerFactory`).
