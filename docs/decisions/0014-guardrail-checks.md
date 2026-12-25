# 0014 — Guardrail checks for the engineering rules

- Date: 2026-12-25
- Status: decided by the author (2026-12-25)

## Context

CLAUDE.md states the architecture rules in prose: Core knows nothing of MCP or the wiki, services reach the file system, time, processes, the network and the environment through injected abstractions, classes stay small. Prose rules are checked only when someone reads the code with them in mind. The author's shared repository template has machine checks for them.

## Decision

Four checks, run by every build or every unit test run:

- **Banned APIs:** `Microsoft.CodeAnalysis.BannedApiAnalyzers` (MIT, build-time only) in every project under `src`, wired once in `src/Directory.Build.props`, with one list, `src/BannedSymbols.txt`. It bans `System.IO.File`, `Directory`, `FileInfo`, `DirectoryInfo`, `DateTime.Now/UtcNow/Today`, `DateTimeOffset.Now/UtcNow`, `Process.Start`, the `HttpClient` constructors, `Environment.GetEnvironmentVariable(s)`, `Thread.Sleep` and `Console.Write(Line)`, each with a message that names what to use. RS0030 fails the build because warnings are errors.
- **The file system** is reached through `IFileSystem` (TestableIO.System.IO.Abstractions, MIT), registered once as the real `FileSystem` and injected. `ISharedFileReader` and `IFileWriter` stay the way to read and write content, because they carry the sharing and atomic-write rules. `FileStream` is not banned: those two services and the change store's lock need a real handle.
- **Wrappers that suppress RS0030**, each with a comment: `SystemEnvironment` (`ISystemEnvironment`), `ThreadPause` (`IPause`), `ExeRunner` (`IExeRunner`), and `UpdaterFactory`, the one place that creates an `HttpClient`, because the updater is the server's only network user and also runs before the container exists.
- **Dependency direction** (`tests/Scrivener.Tests.Unit/Architecture/WhenInspectingSrcAssemblies/ShouldKeepDependencyDirection`): by reflection, `Scrivener.Core` references no MCP, hosting, `Scrivener.Wiki` or `Scrivener.Mcp`; `Scrivener.Wiki` references no MCP, hosting or `Scrivener.Mcp`; types in a `Models` namespace name no `Services` types.
- **Constructor size** (`ShouldKeepConstructorsSmall`): no non-private constructor has more than 10 parameters. Two positional records had 11 when this was measured (`ArticleImport`, and `DocumentMetadata`, whose fields are a tool's public contract); each keeps its count as a ceiling that may only come down.
- **Equality contract** (`ShouldHonourEqualityContract`): a non-record type that writes its own `Equals(object)` needs a sample pair of equal instances. No type does today.
- `ShouldFindTheSourceTypes` fails when a rename empties what the other checks scan.

## Why

- A failing build or test is noticed at once; a review comment comes late and only when someone looks.
- Reflection over compiled assemblies needs no extra package and sees exactly what ships.
- The tests keep working on real files in temp folders, so the change of abstraction did not change what they prove.

## Consequences

- The checks are tripwires. A new allow-list entry, a higher ceiling, a new `#pragma warning disable RS0030` or a removed ban needs the author's approval, like any SOLID exception.
- `LinkedArticles` moved from `Exchange/Models` to `Exchange/Services`: it holds the state of one operation and uses services, so it was never a model.
- The reflection checks look at signatures, not method bodies; the banned-API analyzer covers bodies.
- TestableIO.System.IO.Abstractions ships inside the exe; its licence is on the allow-list that Health checks.
