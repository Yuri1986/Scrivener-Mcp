# 001 — Bring the repository to the shared repository template

2026-12-25 · asked by the author: "adapt the repository fully" to the template that the author's repositories share,
leaving what only a public repository can have for the day this one becomes public, and leaving this server's own
choices as they are.

## What changes

1. **Files for Claude sessions:** `.claude/` (settings with permissions and hooks, commands, the close-worktree skill),
   `.mcp.json` (CodeGraph), `claude-working-directory/`.
2. **GitHub files:** `SECURITY.md`, `CODEOWNERS`, the pull request template, issue templates, `dependabot.yml`.
3. **Workflows:** `watchdog.yml` and `moderation.yml` with their scripts and tests.
4. **Docs:** `docs/spec.md`, `docs/testing.md`, and ADRs in `docs/decisions/` for the decisions already made.
5. **Git settings:** the Claude lines in `.gitignore`.
6. **Guardrails (a second pull request):** a banned-API list with the abstractions it points to, and architecture
   tests for the layer rules.

## What stays as it is, on purpose

- CI on Windows only (ADR 0004), GitHub's cron for the daily runs (ADR 0005), no wiki, `AnalysisLevel=latest-recommended`.
- `.gitattributes` keeps `* text=auto` without `eol=lf`: on Windows, `dotnet format` with the default `.editorconfig`
  asks for CRLF where it re-wraps a line, so an LF working tree fails the format check there (tried in this change).

## Waiting for a public repository

- Rulesets for `main` and for release tags, required status checks.
- Secret scanning, push protection, CodeQL in Health, private vulnerability reporting.
- Removing `GitHubToken` from the update instructions.

## Verification

- Container: build, format check, all tests, script tests.
- CI on Windows: the same, plus the script tests under Git Bash.
