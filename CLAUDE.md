# CLAUDE.md — project conventions

An MCP server (stdio, .NET 10) for Scrivener 3 projects on Windows. The specification and the order of stages
are in the task description; the status of the current stage is in the README.

## Language

Everything in this repository and on GitHub is in English: code, comments, tool descriptions, messages, documentation, configuration,
scripts, commits, branch names, pull requests, issues and release notes. This holds even when the conversation is in another language.
Polish stays only in test data that checks Polish characters (including `tests/fixtures/`) and in text the server recognises in existing projects.

## Inviolable rules

1. **The Draft/Manuscript is untouchable.** The server never changes the content of documents in the Draft folder
   (recognised by the type of the binder item, not by its title). `WritePolicy` enforces this in code;
   every write operation goes through `WritePolicy`. Tests cover every refusal path.
2. **The wiki is the source of truth** for articles about the story world. `pull_from_wiki` is routine; `push_to_wiki`
   to an existing article requires `confirm=true` and shows a diff first. A conflict overwrites nothing.
3. **Only synthetic content in the repository.** Never add files from the author's real project,
   wiki, backups, logs, change journal or state files, not even "temporarily" for debugging.
   No paths with a user name and no real project names in code, tests, documentation
   or examples. Use `C:\Writing\Example.scriv` and the like. The repo must be ready to be made public
   without a review of its history.
4. **stdout belongs to the MCP protocol.** Logs go only to stderr and to a file
   (`%LOCALAPPDATA%\ScrivenerMcp\logs`). No `Console.WriteLine` in server code.
   Exception: `UpdateCommand`, that is the terminal commands, which finish before MCP starts.
5. **Write only when the project is closed and `AllowWrites=true`**, with a backup before the change, validation
   after it, a journal entry and automatic restore when validation fails.
6. **No network and no API keys.** Claude analyses text on the client side. The only exception is updating from this repository's Releases
   (`src/Scrivener.Mcp/Updates`): off by default in the server (`CheckForUpdates`), always available as `ScrivenerMcp.exe update`.
   The repository address is a constant in the code, and `GitHubToken` never appears in logs, messages or tool results.

## Scrivener format

Do not assume the format from memory or from the code of other servers (zaphodsdad/scrivener-mcp and
writerslogic/scrivener-mcp are only functional inspiration; do not copy code).
The only source is `docs/FORMAT.md`, based on a test project
created in Scrivener for Windows (`tests/fixtures/`). Mark a finding that is not confirmed on a test file as
unverified.

## Division of work and verification

| Where | What |
| --- | --- |
| Cloud (Linux container) | code, system-independent tests, documentation, PRs |
| CI `windows-latest` | the full tests, including `WindowsOnly`; the only authoritative source |
| Author's computer | manual test, Claude Desktop |

- A change that depends on Windows or Scrivener is **not verified** until it passes CI
  on Windows and, where applicable, the author's manual test. Say plainly what needs a local check.
- `dotnet test` in the container must not report false failures: mark tests that need Windows with
  `[WindowsOnlyFact]` / `[WindowsOnlyTheory]`.
- After each stage: a short summary (what works, what passed CI, what needs a local test
  with a list of steps, open questions).

## Code conventions

- `net10.0` (not `net10.0-windows`). `RuntimeIdentifier` only when publishing (`publish.ps1`, CI).
- Package versions are central, in `Directory.Packages.props`. Warnings are errors.
- Windows-only code goes behind an interface; the implementation has `[SupportedOSPlatform("windows")]`.
- Layers: `Scrivener.Core` (model, parser, write policy; no MCP), `Scrivener.Wiki`
  (`IWikiStore`, `IWikiDialect`), `Scrivener.Mcp` (MCP tools, hosting), `Scrivener.Tests`.
- Read files through `SharedFile` (`FileShare.ReadWrite | FileShare.Delete`).
- Every MCP tool has correct annotations `ReadOnly` / `Destructive` / `Idempotent` / `OpenWorld=false` (`install_update`: `OpenWorld=true`).
- Tool results are serialized without escaping non-ASCII characters.
- Paths: no truncation, with support for >260 characters, Unicode and spaces; tests use Polish characters.
- Save `.ps1` files as UTF-8 with BOM (Windows PowerShell 5.1).
- Material in `tests/fixtures/` is binary for git (`.gitattributes`): no line-ending conversion.

## Commands

```bash
scripts/cloud-setup.sh          # SDK + restore in the container
dotnet build
dotnet test
dotnet test --filter-not-trait "Category=WindowsOnly"
```
