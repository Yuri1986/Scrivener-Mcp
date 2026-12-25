# 0003 — Code cleanup with dotnet format and the default .editorconfig

- Date: 2026-12-25
- Status: decided by the author (2026-12-25)

## Context

Style rules that only a review checks drift. The author wants the same strict, machine-checked style as in their other repositories.

## Decision

- `.editorconfig` is what `dotnet new editorconfig` creates, with one approved change: `csharp_style_prefer_primary_constructors = false:suggestion`. Nobody edits it without the author's approval; `.claude/settings.json` denies Claude the edit.
- `dotnet format` is the only cleanup tool. CI runs `dotnet format --verify-no-changes --severity info` and then a cleanup that must leave no diff.
- A Claude PostToolUse hook formats each edited `.cs` file.
- The cleanup never touches `tests/fixtures/` or `.ps1` files.

## Why

- `dotnet format` is free, ships with the SDK and gives the same result on every machine.
- The default `.editorconfig` needs no maintenance and no debate.

## Consequences

- Analyzer findings at `info` level that the formatter can't fix have to be fixed in the code.
- The cleanup scripts run two passes, because a fix from the first pass can leave whitespace for the second.
