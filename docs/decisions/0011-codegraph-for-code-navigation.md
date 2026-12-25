# 0011 — CodeGraph for code navigation

- Date: 2026-12-25
- Status: decided by the author (2026-12-25)

## Context

Claude sessions answer structural questions (who implements an interface, what calls a class) by reading many files.

## Decision

- `.mcp.json` registers the CodeGraph MCP server, and `.claude/CLAUDE.md` says when to use it.
- A SessionStart hook installs a pinned CodeGraph and builds or syncs the index in cloud sessions only; local machines install it by hand. Its telemetry is off.
- The index (`.codegraph/`) is git-ignored.

## Why

- One call answers what would otherwise take a search and several reads.

## Consequences

- Without the CLI the hooks do nothing, so the repository works the same without CodeGraph.
- Bump the pinned version in `.claude/hooks/session-start.sh`.
