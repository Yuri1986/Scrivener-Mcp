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
GITHUB_REPOSITORY=Yuri1986/scrivener-mcp scripts/ci/check-wiki-links.sh                               # links of docs/wiki/ and README.md
for t in scripts/tests/*.test.sh; do "$t"; done                                                       # CI scripts
scripts/cleanup.sh                                                                                    # format, then the check CI runs
```

On Windows `./publish.ps1` builds the single-file exe and prints a ready snippet for `claude_desktop_config.json`.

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

## Development in the cloud

`scripts/cloud-setup.sh` installs the .NET 10 SDK if it is missing and runs `dotnet restore`.
It first tries the official `dotnet-install.sh` (channel 10.0) and, when that domain is unavailable,
the `dotnet-sdk-10.0` package from the Ubuntu archive (apt).

Required network access (established when the script was first run, 2026-12-21):

| Domain | Purpose | Notes |
| --- | --- | --- |
| `api.nuget.org` | `dotnet restore` | always required |
| `builds.dotnet.microsoft.com` | `dotnet-install.sh` and the SDK download | **not** covered by the default access level |
| `archive.ubuntu.com`, `security.ubuntu.com` (`*.ubuntu.com`) | apt: `dotnet-sdk-10.0` (fallback) | covered by the default access level |

With the default access level the script installs the SDK from apt; this is enough for building and testing.
To use the official installer (the newest SDK release), add `builds.dotnet.microsoft.com`
to the environment's own list of domains.
.NET telemetry is off (`DOTNET_CLI_TELEMETRY_OPTOUT`, `TESTINGPLATFORM_TELEMETRY_OPTOUT`).

The container **cannot** verify: Scrivener's behaviour, the format of a project created on Windows,
file locks and atomic writes on NTFS, detection of the `Scrivener.exe` process, long Win32 paths,
the MSIX path of Claude Desktop, or whether the exe works. A change in these areas is not verified
until it passes CI on Windows and, where applicable, the author's manual test.
