# Building and testing Scrivener MCP

How to build the server and run its tests. The product behaviour is in [spec.md](spec.md), the engineering rules in
[CLAUDE.md](../CLAUDE.md), the workflows in [RELEASING.md](RELEASING.md), and the steps only the author can run in
[MANUAL-TEST.md](MANUAL-TEST.md).

## Build and test

Requires the .NET SDK pinned in [global.json](../global.json). In a cloud container, `scripts/cloud-setup.sh` installs
it and restores the packages.

```sh
dotnet build ScrivenerMcp.slnx
dotnet test --solution ScrivenerMcp.slnx
dotnet test --project tests/Scrivener.Tests.Integration --treenode-filter "/*/*/ForDraftContent/*"   # one test class
for t in scripts/tests/*.test.sh; do "$t"; done                                                       # CI scripts
scripts/cleanup.sh                                                                                    # format, then the check CI runs
```

The tests use TUnit on Microsoft.Testing.Platform (ADR 0002).

## Where a change is verified

| Where | What it proves |
| --- | --- |
| Cloud session (Linux container) | the build, the format check, and every test that doesn't need Windows |
| CI on `windows-latest` | everything, including the Windows-only tests; the only authoritative run (ADR 0004) |
| The package workflow | the published exe: the end-to-end tests again, and replacing a running exe |
| The author's computer | Scrivener's own behaviour and the MCP client: [MANUAL-TEST.md](MANUAL-TEST.md) |

Outside Windows, tests marked `[RunOn(OS.Windows)]` are reported as skipped, and so are the tests of the published exe
unless `SCRIVENER_E2E_EXE` points to one. Two tests of symbolic links run only outside Windows, where creating a link
needs no privilege.

## Layers

| Project | What it holds | Touches |
| --- | --- | --- |
| `Scrivener.Tests.Common` | no tests: the fixture copy, fakes, ready-made services | |
| `Scrivener.Tests.Unit` | text, RTF, versions, dialects, paging, and the architecture checks (ADR 0014) | no files, no processes |
| `Scrivener.Tests.Integration` | reading, writing, wiki, updates | a copy of `tests/fixtures/` in temp folders |
| `Scrivener.Tests.E2E` | the server process over stdio; the published exe | a server process per test |

Inside a project the folders are concern, then scenario: `Writing/WhenApplyingChange/ForDraftContent.cs`. The rules
for names, base classes and shared helpers are in CLAUDE.md, "Folder structure".

## Fixtures

`tests/fixtures/` holds one synthetic Scrivener project, style samples and wikis in each dialect. They are binary for
git: no line-ending conversion and no formatter, because the tests check bytes. A test copies what it changes to a temp
folder first. Nothing from a real writing project ever goes there.

## Script tests

Logic of the workflows lives in `scripts/ci/`, with tests in `scripts/tests/` that run against a fake `gh`. CI runs
every `*.test.sh` there; the moderation rules are tested with `node --test`.
