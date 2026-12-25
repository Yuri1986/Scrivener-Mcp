# SOLID exceptions

Every exception to SOLID needs the author's approval before the code is written (see `CLAUDE.md`). Each approved exception gets a row here and a code comment on the class that points to its row.

## Approved exceptions

| Date | Class | Principle | Reason | Approved by |
| --- | --- | --- | --- | --- |
| | *none yet* | | | |

## Known deviations

The code below was written before the rules in `CLAUDE.md` were adopted (2026-12-25). It is neither approved nor a model for new code. Each entry stays here until it is either changed to follow the rule or moved to the table above with the author's approval. Don't add entries: new code follows the rules.

### Static classes with behaviour

`CLAUDE.md` allows static classes only for the entry point, constants, syntax-only extension methods, parsing factories on a value object and statics a framework requires. These classes hold logic that callers can't replace in tests.

| Group | Classes | What following the rule would take |
| --- | --- | --- |
| File system access | `SharedFile`, `PathGuard`, `WikiPaths`, `EncodingSetup`, `AtomicFileWriter.Retry` | An injected file-system abstraction, so that tests need no real files and retries need no real waiting (`Thread.Sleep`). |
| Reading a project | `ScrivxParser`, `SnapshotIndex`, `IntegrityCheck`, `ScrivenerProject.Open` | Injected readers. `ScrivenerProject` creates itself from disk, so it is both a model and a loader. |
| Writing a project | `RtfWriter`, `ScrivenerXml`, `SearchIndex`, `DocsChecksum` | Injected services used by `ProjectWriter` and `ProjectEditor`. |
| Text algorithms | `MarkdownParser`, `MarkdownMerge`, `TextDiff`, `FrontMatter`, `TextTools`, `YamlText`, `MarkdownCode` | Injected services. They are pure functions of their arguments, so the gain is small. |
| Server | `Paging`, `ExeVersion`, `UpdateCommand`, `WikiDialects`, `ProjectSession.Guard` | `UpdateCommand` runs before the container exists and should use instances. `WikiDialects` is a fixed list: a new dialect means editing it (open/closed). |

`PolishMarkers` and `BinderItemTypes` hold only constants and are allowed.

### Dependencies created in place

| Class | What it creates | What following the rule would take |
| --- | --- | --- |
| `GitHubReleases` | its own `HttpClient` | `IHttpClientFactory`, which needs the `Microsoft.Extensions.Http` package. |
| `WikiSession` | a `FileWikiStore` per use | An injected store factory. |
| `ProjectWriter` | a `ChangeJournal` per backup directory | An injected journal factory. |
| `FileLoggerProvider` | reads the system clock (`DateTime.Now`) | An injected `TimeProvider`. |

### Flags and tuples in signatures

`CLAUDE.md` asks for an enum or a small record instead of a `bool` that switches behaviour or a tuple across a class boundary.

| Member | Flag or tuple |
| --- | --- |
| `WikiSync.Pull`, `WikiSync.Push` | `bool force`, `bool confirm` |
| `ProjectEditor.UpdatePage` | `bool overwrite` |
| `ScrivenerProject.Items` | `bool includeTrash` |
| `TextTools.MentionPattern` | `bool wholeWord`, `bool caseSensitive` |
| `FrontMatter.SetLink`, `FrontMatter.SetField` | `bool exists`, a list of `(Name, Value)` tuples |
| `FrontMatter.Find` | returns `(int Length, string Yaml)` |

### Classes with more than one responsibility

| Class | Responsibilities |
| --- | --- |
| `ProjectEditor` (about 600 lines) | synopses, notes, metadata, pages and article import |
| `ProjectWriter` (about 500 lines) | the write transaction, backups, the journal's location, undo and recovery after an interrupted write |
