# Scrivener MCP — Engineering rules (CLAUDE.md)

This document is the binding set of engineering rules for Claude Code in this repository. What the server does is in `docs/spec.md` (the contract) and `docs/wiki/` (the user guide, published as the GitHub wiki). Each notable decision has a short record in `docs/decisions/`, cited here as "ADR NNNN".

## About the server

Scrivener MCP is an MCP server (stdio, .NET 10) for Scrivener 3 projects on Windows. It reads a project, writes outside the manuscript, edits the text of the manuscript only when a separate setting allows it, and exchanges articles with a wiki kept as Markdown files.

- **Behaviour:** `docs/spec.md`, and for the user `docs/wiki/`. Update both in the same change when behaviour changes.
- **User guide:** `docs/wiki/` is the only source of the GitHub wiki (ADR 0019). `wiki.yml` publishes it from `main` and overwrites edits made in the wiki itself. Links between pages are full wiki URLs, and `scripts/ci/check-wiki-links.sh` checks them in CI. `README.md` only says what the server can do and what it needs, and links to the wiki: no instructions there.
- **Building and testing:** `docs/testing.md`.
- **Scrivener's file format:** `docs/FORMAT.md` (see "Scrivener format" below). The wiki's format: `docs/WIKI-FORMAT.md`.
- **Manual test on the author's computer:** `docs/MANUAL-TEST.md`. Releases and workflows: `docs/RELEASING.md`.

## Language

Everything in this repository and on GitHub is in English: code, comments, tool descriptions, messages, documentation, configuration, scripts, commits, branch names, pull requests, issues and release notes. This holds even when the conversation is in another language.

- Polish stays only in test data that checks Polish characters (including `tests/fixtures/`) and in `PolishMarkers`: the text the server recognises in existing projects, and the author's "yes" and "no".

## Inviolable rules

These six rules come before every other rule in this document.

1. **The Draft/Manuscript is untouchable unless the author opens it.** Without `AllowManuscriptEdits=true` the server never changes the content of documents in the Draft folder (recognised by the type of the binder item, not by its title), also with `AllowWrites=true`. With both settings on, only `edit_manuscript` may change it, and only the text: formatting, links, comments, footnotes and images stay byte for byte, or the edit is refused (ADR 0016). `WritePolicy` enforces this in code; every write operation goes through `WritePolicy`. Tests cover every refusal path.
2. **The wiki is the source of truth** for articles about the story world. `pull_from_wiki` is routine; `push_to_wiki` to an existing article requires `confirm=true` and shows a diff first. A conflict overwrites nothing.
3. **Only synthetic content in the repository.** Never add files from the author's real project, wiki, backups, logs, change journal or state files, not even "temporarily" for debugging. The repository is public, so it also holds no personal data of the author and no link to a Claude session (see "Personal data and session links" and "Machine-agnostic code").
4. **stdout belongs to the MCP protocol.** Logs go only to stderr and to a file (`%LOCALAPPDATA%\ScrivenerMcp\logs`). No `Console.WriteLine` in server code. Exception: `UpdateCommand`, that is the terminal commands, which finish before MCP starts.
5. **Write only when the project is closed and `AllowWrites=true`**, with a backup before the change, validation after it, a journal entry and automatic restore when validation fails.
6. **No network and no API keys.** Claude analyses text on the client side. The only exception is updating from this repository's Releases (`src/Scrivener.Mcp/Updates`): off by default in the server (`CheckForUpdates`), always available as `ScrivenerMcp.exe update`. The repository address is a constant in the code, and `GitHubToken` never appears in logs, messages or tool results.

## Repository and solution

The code is one `ScrivenerMcp.slnx` solution (the XML solution format, and the .NET 10 default).

- Default branch `main`. Work on feature branches with pull requests. The repository allows only squash merges.
- Central package management (`Directory.Packages.props`), a shared `Directory.Build.props`, and a `global.json` that pins the .NET 10 SDK and the test runner.
- `net10.0`, not `net10.0-windows`, so that the build and the tests work in a Linux container. `RuntimeIdentifier` (`win-x64`) is set only when publishing (`publish.ps1`, CI).

## Folder structure

```
/
├─ src/
│  ├─ Scrivener.Core/               model, parser, RTF and Markdown, write policy and writer, also for the wiki file of a change. No MCP.
│  │  ├─ Common/                    ScrivenerException, the names of the server's operations (ToolNames)
│  │  ├─ Configuration/             ServerOptions
│  │  ├─ IO/                        shared reads, atomic writes, path checks
│  │  ├─ Project/                   the project and its binder, opening and reading it, access rules, searches, integrity check
│  │  ├─ Text/                      diff, front matter, the Markdown grammar, text helpers. Names nothing of Rtf or Markdown.
│  │  ├─ Rtf/                       RTF reader, text edits inside RTF, styles. Names nothing of Markdown.
│  │  ├─ Markdown/                  Markdown to RTF and back: the parser, the RTF writer, the merge. Sits above Rtf and Text.
│  │  └─ Writing/                   WritePolicy, ProjectWriter and the parts of a write, the editors, change journal, search index
│  ├─ Scrivener.Wiki/               the wiki as Markdown files
│  │  ├─ Dialects/                  IWikiDialect and the link syntaxes
│  │  ├─ Storage/                   IWikiStore, the file store, articles
│  │  ├─ Exchange/                  import, export, how an article looks in Scrivener
│  │  └─ Synchronization/           link status, pull and push
│  └─ Scrivener.Mcp/                the exe: Program.cs
│     ├─ DependencyInjection/       service registrations, and the services made before the container (StartupServices)
│     ├─ Hosting/                   sessions, paging, the file log
│     ├─ Tools/                     the MCP tools and their result records
│     └─ Updates/                   update from this repository's Releases
├─ .claude/                         settings.json (permissions, hooks), CLAUDE.md (CodeGraph note), commands/, hooks/, skills/
├─ claude-working-directory/        plans/ and reports/ (committed), scratch/ (git-ignored)
├─ tests/
│  ├─ Scrivener.Tests.Common/       no tests: the fixture copy, fakes, ready-made services
│  ├─ Scrivener.Tests.Unit/         no files and no processes: text, RTF, versions, dialects, paging
│  ├─ Scrivener.Tests.Integration/  a copy of the test project and wikis in temp folders: reading, writing, wiki, updates
│  ├─ Scrivener.Tests.E2E/          the server process over stdio, and the published exe (package workflow)
│  └─ fixtures/                     the synthetic test project, styles and wikis; binary for git
├─ docs/
│  ├─ spec.md                       what the server does: the contract the tests cover
│  ├─ testing.md                    building, the test layers, where a change is verified
│  ├─ decisions/                    numbered decision records (ADRs)
│  ├─ FORMAT.md                     Scrivener's file format, as verified on the test project
│  ├─ WIKI-FORMAT.md                the story wiki's format and dialects
│  ├─ wiki/                         the user guide: source of the GitHub wiki, one file per page, _Sidebar.md is the menu
│  ├─ MANUAL-TEST.md                the author's manual test, by stage
│  ├─ RELEASING.md                  versions, releases and workflows
│  └─ solid-exceptions.md           approved SOLID exceptions, and what the review left alone on purpose
├─ scripts/                         cloud-setup.sh, cleanup.ps1/.sh, ci/ (workflow logic), tests/ (its tests)
├─ .github/                         workflows/, ISSUE_TEMPLATE/, CODEOWNERS, pull_request_template.md, dependabot.yml, license-allowlist.json
│  └─ workflows/                    ci.yml (PR, push to main), nightly.yml, health.yml, release.yml, watchdog.yml, moderation.yml, wiki.yml (publishes docs/wiki); reusable: package.yml
├─ CLAUDE.md  .mcp.json             this file; the CodeGraph MCP server for Claude sessions
├─ ScrivenerMcp.slnx
├─ Directory.Build.props  Directory.Packages.props  global.json
├─ src/Directory.Build.props  src/BannedSymbols.txt   the banned-API analyzer and its list, for every project under src
├─ .editorconfig                    `dotnet new editorconfig`, with one approved change (see Code style)
├─ .globalconfig                    unused usings fail the build in every project
├─ src/.globalconfig                ConfigureAwait(false) is required in every project under src
├─ .gitignore  .gitattributes
├─ publish.ps1                      publishes the single-file exe
└─ README.md  LICENSE  SECURITY.md
```

- **Layers:** `Scrivener.Core` references nothing of MCP and not `Scrivener.Wiki`. It knows the wiki only as a file a change writes: where it lies, its link block and exchange state, and the rules for writing it (ADR 0017). Reading a wiki, its dialects, the exchange and the decisions of a sync are `Scrivener.Wiki`, which references Core. `Scrivener.Mcp` references both and is the only project that knows MCP, hosting and the network.
- Namespaces always match folders (the default `.editorconfig` rule `dotnet_style_namespace_match_folder`).
- **Scrivener.Tests.Common** has no tests, so it follows the `src` layout (`IO/Services/FaultyWriter.cs`).

**Test projects** are split by concern, then by scenario, using `When...` / `For...` / `Should...` folders and classes:

- `<Concern>/When<Something happens>/For<Subject or case>.cs`, whose test methods state the expected outcome, or
- `<Concern>/When<Something happens>/Should<Outcome>.cs`, whose test methods name the case, whichever groups more tests together.
- Examples: `Writing/WhenApplyingChange/ForDraftContent.cs`, `Text/WhenRenderingDiff/ShouldLoseNothing.cs`.
- Concerns are the ones of `src` (`IO`, `Project`, `Rtf`, `Text`, `Markdown`, `Writing`, `Dialects`, `Storage`, `Exchange`, `Synchronization`, `Updates`, ...).
- Test classes in different folders may share a name (`ForProjectFromScrivener`); the namespace keeps them apart.
- A base class shared by scenarios sits in the concern folder (`Writing/ProjectWriterTestBase.cs`) and holds what they set up, never tests.
- A fake, a builder or a helper used by more than one test class goes to `Scrivener.Tests.Common`, once.

### Folders inside projects

**`src` projects** are split by concern (`IO/`, `Rtf/`, `Writing/`, ...). Each concern folder holds only the subfolders it needs:

- `Abstractions/`: interfaces.
- `Models/`: records, enums, options, constants and classes that are data (`BinderItem`, `RtfDocument`, `WikiArticle`).
- `Services/`: service classes (implementations), including the MCP tool classes in `Tools/Services/`. An object that reads files for one project or one operation is a service too, created by an injected service rather than by itself (`ScrivenerProject` by `IProjectLoader`).
- `Exceptions/`: exception types.

A project root holds only the `.csproj`, settings files and, in `Scrivener.Mcp`, `Program.cs`. Every other code file belongs in a folder.

- **DI registrations** (`XxxServiceCollectionExtensions` with the `AddScrivenerXxx()` methods) go in `Scrivener.Mcp/DependencyInjection/`: one folder, not per concern, because one registration often covers several concerns.

## Scrivener format

Do not assume the format from memory or from the code of other servers (zaphodsdad/scrivener-mcp and writerslogic/scrivener-mcp are only functional inspiration; do not copy code).

- The only source is `docs/FORMAT.md`, based on a test project created in Scrivener for Windows (`tests/fixtures/`).
- Mark a finding that is not confirmed on a test file as unverified.

## Personal data and session links

Nothing in this repository or on GitHub contains the author's personal data. The rule holds from the first commit of a branch, because history, forks and old revisions keep what a later fix removes. The GitHub login is the only allowed identifier.

- **No description of any kind links to a Claude session or project.** This covers commit messages (including the `Claude-Session` trailer), pull requests, issues, comments, release notes, documents, plans and reports. It holds even when a tool or a session's default instructions add the link.
- **Personal data** is the author's real name, e-mail address, computer and OS user names, and local paths that contain them. No "Requested by" line with a name. In documents write "the author".
- **Commit metadata:** author, committer and `Co-authored-by` lines use the GitHub login with its `noreply` address, or a tool's own `noreply` address.
- Test fixtures, archives, screenshots, logs and release assets are covered too, including what is inside them.
- After opening a pull request, read its description back and remove a link that a tool added. The edit history still shows the first revision, so tell the author, who can delete it in the browser.

## Machine-agnostic code

Code, tests, scripts, docs and committed configuration must work on any machine and must not describe a particular one. Treat the repository as public.

- No paths with a user name, no machine names and no real project names in code, tests, documentation or examples. Use `C:\Writing\Example.scriv` and the like.
- Derive paths from settings (`ProjectRoots`, `WikiRoot`, `BackupDirectory`), well-known OS folders (`Environment.GetFolderPath`), the exe folder or temp folders.
- No assumptions about locale, language or time zone. Use `Path.Combine`, and invariant culture for parsing and formatting machine data.
- Tests create what they need in temp folders, copy `tests/fixtures/` before changing it, and never depend on files outside the repository.
- Paths: no truncation, with support for more than 260 characters, Unicode and spaces. Tests use Polish characters.

## Code style: default .editorconfig, strictly enforced

The `.editorconfig` stays as `dotnet new editorconfig` creates it, with one approved change, and CI fails on every rule in it down to `suggestion` level.

- Don't edit its rules or severities without the author's approval (`.claude/settings.json` denies Claude the edit; ADR 0003).
- **The one approved change:** `csharp_style_prefer_primary_constructors = false:suggestion`, because the code uses no primary constructors (see "No primary constructors" below). Without it `dotnet format` folds explicit constructors back into primary ones.
- The defaults set most style rules to `suggestion` or `silent`, which on their own would never fail a build. "Strictly enforced" therefore means:
  - `Directory.Build.props`: `EnforceCodeStyleInBuild=true`, `TreatWarningsAsErrors=true`, `AnalysisLevel=latest-recommended`, `Nullable=enable`, `GenerateDocumentationFile=true` (IDE0005, unused usings, needs it). CS1591 (missing XML docs) is suppressed.
  - CI runs **`dotnet format --verify-no-changes --severity info`**, which fails the build on every `.editorconfig` rule down to `suggestion` level, without changing the file.
  - An unused using is a build error in every project: the repository-root `.globalconfig` sets `dotnet_diagnostic.IDE0005.severity = warning`, which `TreatWarningsAsErrors` makes an error, because the default `.editorconfig` leaves IDE0005 hidden.
- Every change must pass both locally before it's pushed.

## Code cleanup with dotnet format, mandatory for every C# file

Every `.cs` file goes through `dotnet format`, and CI rejects any file that would still change. Only free and open-source tools are used.

- **After creating or changing any `.cs` file, run:** `dotnet format ScrivenerMcp.slnx --severity info --include <changed files>`.
- **The whole solution:** `scripts/cleanup.sh` or `scripts/cleanup.ps1`. They run the cleanup twice, because a fix from the first pass can leave whitespace for the second, and then verify.
- **CI check:** `dotnet format ScrivenerMcp.slnx --severity info` on the whole solution, then `git diff --exit-code`. Any diff fails the build.
- `dotnet format` is the arbiter. If an IDE's own cleanup disagrees with it, settle it in the IDE's settings file, never in `.editorconfig`.
- The cleanup touches only `.cs` files. Never run a bulk formatter over `tests/fixtures/` or over `.ps1` files (see "Files and encodings").

## SOLID, with exceptions only by the author's permission

All code follows SOLID. Any exception needs the author's approval before the code is written.

- **S — single responsibility:** one reason to change per class. MCP tool classes hold no logic beyond describing the tool, calling a service and shaping the result. Services do one job (`ProjectAccess`, `ProjectState`, `WritePolicy`, `ProjectWriter`, `WikiLinks`, `WikiSync`, `GitHubReleases`, ...).
- **O — open/closed:** a new wiki dialect is added by implementing `IWikiDialect` and registering it in the container, and a new store to read from by implementing `IWikiStore` and `IWikiStoreFactory`, without editing their callers. Writing to a wiki goes through `ProjectWriter` to a file (ADR 0017). Windows-only behaviour is added through an interface and its implementation.
- **L — Liskov substitution:** every implementation honours its interface contract. No `NotSupportedException` in a subtype where callers expect behaviour.
- **I — interface segregation:** small interfaces (`IFileWriter`, `IScrivenerProcessDetector`, `IUpdateStatus`), not one big platform interface. An interface with one implementation and no substitute in the tests stays, by the author's decision (ADR 0018). A new service without state needs one: without it the analyzer (CA1822) makes its methods static.
- **D — dependency inversion:** services are composed in one composition root (`Program.cs` and `DependencyInjection/`, `Microsoft.Extensions.DependencyInjection`). No `new` of services inside other services, no `IServiceProvider` in a constructor, and no static state. Time comes from an injected `TimeProvider`, the file system from an injected `IFileSystem` (System.IO.Abstractions), the environment from `ISystemEnvironment`.

**Minimize static classes.** Whatever an injected class can do is done by a class registered in the container and injected, so it can be replaced in tests. Static classes and static members are allowed only for:

- the entry point (`Program`) and the composition root, which create the container;
- constants and `static readonly` values with no behaviour (for example `BinderItemTypes`);
- extension methods that only adapt syntax and hold no logic worth replacing;
- parsing factories on a value object (`ReleaseVersion.TryParse`, `UpdateChannel.Parse`), like the framework's own `int.TryParse`;
- statics a framework requires.

Where code runs before the container exists (the `update` command), use an instance of the implementation directly rather than a static helper. Any other static class is a SOLID exception and needs the author's approval. No static class with behaviour is left in the code, so a new one is always a new exception.

**Service lifetimes.** The server is one process that serves one client, so services are singletons, and they keep no state of one request. The state that outlives a request has one home each (`ProjectSession` for the open project, `UpdateMonitor` for the last update check). The MCP SDK creates the tool classes itself. Objects created outside the container are registered as instances: the ones the terminal commands need before the container exists are made once, in `StartupServices`. Scoped isn't used.

**Windows-only code** goes behind an interface; the implementation has `[SupportedOSPlatform("windows")]`. The platform analyzer (CA1416) is on.

**No primary constructors.** Classes and structs declare an explicit constructor that null-checks each injected reference dependency (`ArgumentNullException.ThrowIfNull`) and assigns `private readonly` fields. Test code needs no null checks. Positional records are fine.

**One type per file.** Each class, record, struct, interface and enum lives in its own file named after it. The only exception is a private nested type used solely by its containing class (and only ever going to be).

**Exceptions:** when a SOLID principle can't reasonably be followed, **stop and ask the author before writing the code.** Give the class, the principle, why, and the alternative considered. Record each approved exception in `docs/solid-exceptions.md` (date, class, principle, reason, approval) and mention its entry in a code comment on the class. Unapproved violations aren't merged.

## Guardrails: rules the build and the tests check

Four machine checks hold the architecture rules (ADR 0014). They are tripwires: a new allow-list entry, a higher ceiling, a new `#pragma warning disable RS0030` or a removed ban needs the author's approval, like any SOLID exception.

- **Banned APIs** (`src/BannedSymbols.txt`, `Microsoft.CodeAnalysis.BannedApiAnalyzers` in every project under `src`): `File`, `Directory`, `FileInfo`, `DirectoryInfo`, `DateTime.Now/UtcNow/Today`, `DateTimeOffset.Now/UtcNow`, `Process.Start`, `new HttpClient`, `Environment.GetEnvironmentVariable(s)`, `Thread.Sleep`, and every `Console.Write(Line)`, `Console.OpenStandardOutput` and `Console.SetOut`. `Console.Out` stays allowed, because the terminal commands print through it (inviolable rule 4). Each message names what to use instead. RS0030 is suppressed only in the class that is the abstraction: `SystemEnvironment`, `ThreadPause`, `ExeRunner`, and `UpdaterFactory` for the updater's one `HttpClient`.
- **Dependency direction** (`tests/Scrivener.Tests.Unit/Architecture`): `Scrivener.Core` references no MCP, hosting, `Scrivener.Wiki` or `Scrivener.Mcp`; `Scrivener.Wiki` references no MCP, hosting or `Scrivener.Mcp`; types in a `Models` namespace name no `Services` types; inside `Scrivener.Core`, `Text` names nothing of `Rtf` or `Markdown`, and `Rtf` nothing of `Markdown`.
- **Constructor size:** at most 10 parameters. A class above the limit keeps its count as a ceiling that may only come down.
- **Equality contract:** a non-record type that writes its own `Equals(object)` needs a sample pair of equal instances in the test.

## Rules the reviews added

These have no automatic check, so reviews look for them.

- **A store never writes over what it couldn't read.** A read that failed or was cancelled doesn't count as loaded. This covers the change journal, the link state in front matter and the search index.
- **No flags or text codes in signatures.** No `bool` parameter that switches behaviour, no string that stands for a choice, no tuple across a class boundary. Use an enum or a small record. A result that is "this or that" is a type that says which. The parameters of MCP tools are the exception, because their shape is the tool's public contract.
- **"No change" is explicit.** Return a value that says so (`null`, an enum, a result record). Never infer it from reference identity or by comparing texts.
- **Cancellation.** Clean-up sits in one `finally` and runs on every exit path. `OperationCanceledException` is never swallowed or turned into another error. An exception that wraps another keeps it as the inner exception.
- **One home per fact.** A file-name rule, a path grammar, a default name or a comparison rule lives in one place and is asked there.
- **Refactoring commits change no behaviour.** Log entries, tool descriptions, the order of operations and the moment a value is read count as behaviour. A behaviour change is a separate change with its test and user guide update.

## Async: ConfigureAwait(false)

Every `await` in the projects under `src` uses `.ConfigureAwait(false)`, and the build fails without it.

- Enforced by analyzer CA2007 through `src/.globalconfig`, so `.editorconfig` stays as it is. The tests are not covered.
- The server has no synchronization context to return to, and `Scrivener.Core` and `Scrivener.Wiki` are libraries that must not assume one.

## Logging

Every class that logs gets an `ILogger<T>` injected (`Microsoft.Extensions.Logging`). stdout belongs to the MCP protocol (inviolable rule 4), so logs go to stderr and to the file sink (`FileLoggerProvider`).

- No static loggers.
- Use message templates with named placeholders (`"Could not check for a new version: {Reason}"`), never string interpolation, so entries stay structured (CA2254 checks this). Prefer `[LoggerMessage]` methods.
- Levels: `Debug` for detail useful only when diagnosing, `Information` for actions and their results, `Warning` for recoverable problems (an update check failed), `Error` for a failed operation, `Critical` for a crash.
- Log an exception once, where it is handled. Don't log and rethrow.
- Never log secrets (`GitHubToken`, authorization headers) or text from the author's project. Paths and document identifiers are fine.

## Tool contracts

The MCP tools are the server's public interface.

- Every MCP tool has correct annotations `ReadOnly` / `Destructive` / `Idempotent` / `OpenWorld=false` (`install_update`: `OpenWorld=true`).
- Tool results are serialized without escaping non-ASCII characters.
- A tool's name, parameters and description change only as a deliberate behaviour change, with the user guide updated (`docs/wiki/Tool-reference.md`).

## Files and encodings

- Read file content through `ISharedFileReader` (`FileShare.ReadWrite | FileShare.Delete`), because Scrivener may have the files open. Everything else on the file system (existence, listing, folders, moves) goes through the injected `IFileSystem`.
- Save `.ps1` files as UTF-8 with BOM (Windows PowerShell 5.1).
- Material in `tests/fixtures/` is binary for git (`.gitattributes`): no line-ending conversion, no formatter.

## Tests: TUnit

All automated tests use TUnit on Microsoft.Testing.Platform (`global.json`, `test.runner`), and every bug fix comes with a test that fails without it.

- `dotnet test` in the container must not report false failures: mark tests that need Windows with `[RunOn(OS.Windows)]`. Outside Windows they are reported as skipped.
- TUnit style: `[Test]` with `[Arguments]` or `[MethodDataSource]` for cases, assertions are awaited (`await Assert.That(actual).IsEqualTo(expected)`), and test methods are instance methods. A sequence whose order matters is compared with `IsEquivalentTo(expected, CollectionOrdering.Matching)`, because `IsEquivalentTo` alone ignores the order.
- Tests cover every refusal path of `WritePolicy` (inviolable rule 1).
- **Unit** (`Scrivener.Tests.Unit`): no files and no processes. **Integration** (`Scrivener.Tests.Integration`): real files in temp folders, on a copy of `tests/fixtures/`. **E2E** (`Scrivener.Tests.E2E`): starts the server and talks to it over stdio, so a change to the composition root is covered there; the package workflow runs it again on the published exe.
- One test checks one behaviour, and its expected outcome is exact: no test that accepts either of two outcomes, and none that depends on what runs on the computer.
- `tests/fixtures/` stays one folder for all test projects, because Integration and E2E use the same project and wikis.

## Division of work and verification

| Where | What |
| --- | --- |
| Cloud (Linux container) | code, system-independent tests, documentation, PRs |
| CI `windows-latest` | the full tests, including the Windows-only ones, and the format checks; the only authoritative source |
| Author's computer | manual test, Claude Desktop |

- A change that depends on Windows or Scrivener is **not verified** until it passes CI on Windows and, where applicable, the author's manual test. Say plainly what needs a local check.
- After each stage: a short summary (what works, what passed CI, what needs a local test with a list of steps, open questions).

## Working with Claude sessions

The repository carries its own instructions, permissions, hooks and tools for Claude Code, all machine-agnostic.

- **Plans and reports:** a feature or larger change starts with a plan in `claude-working-directory/plans/` (`NNN-short-name.md`) and ends with a report in `claude-working-directory/reports/`. Small fixes need neither.
- **Decisions:** a notable choice gets a short ADR in `docs/decisions/` (context, decision, why, consequences), dated and marked as decided by the author. Rules stay here; the ADR holds the reasoning, so the next session doesn't ask again.
- **Hooks** (`.claude/settings.json`): after every edit of a `.cs` file, `dotnet format` runs on it. In cloud sessions a SessionStart hook installs CodeGraph and builds its index (ADR 0011).
- **Commands:** `/cleanup`, `/test-all`, `/release-check`. **Skill:** `close-worktree`, after a pull request is merged.
- **Pull requests:** every change reaches `main` through a squash-merged pull request with green CI. The body says what changed and why, what was tested where, and what still needs the author's local check. A pull request that must also pass something CI doesn't run starts as a draft.
- **Scripts:** workflow logic lives in `scripts/ci/*.sh`, each with a test in `scripts/tests/`, not in inline YAML.
- **Stop and ask** before writing code when a SOLID principle can't be followed, an inviolable rule seems to be in the way, or a file's home is unclear.

## Commands

```bash
scripts/cloud-setup.sh          # SDK + restore in the container
dotnet build
dotnet test
dotnet test --project tests/Scrivener.Tests.Integration --treenode-filter "/*/*/ForDraftContent/*"   # one test class
scripts/cleanup.sh              # dotnet format on the whole solution, then the check CI runs
```

## Definition of done (every change)

- [ ] Builds with zero warnings.
- [ ] `dotnet format --verify-no-changes --severity info` passes, and a cleanup run produces no diff.
- [ ] New code has tests; the tests pass in the container and in CI on Windows.
- [ ] None of the inviolable rules is weakened, and every write still goes through `WritePolicy`.
- [ ] No unapproved SOLID exception, and no new guardrail allow-list entry or RS0030 suppression without approval.
- [ ] One type per file, no primary constructors, `ConfigureAwait(false)` on every `await` under `src`.
- [ ] `docs/spec.md`, `docs/wiki/` and the other docs are updated if behaviour changed.
- [ ] No personal data and no Claude session or project link in files, commits or the pull request.
- [ ] What needs the author's local check is said plainly.
