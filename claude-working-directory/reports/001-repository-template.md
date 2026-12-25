# 001 — Repository template report

2026-12-25 · plan: `claude-working-directory/plans/001-repository-template.md` · two pull requests.

## Done

| Part | Where |
| --- | --- |
| Claude session files, GitHub files, watchdog and moderation workflows, spec, testing guide, ADRs 0001 to 0013 | first pull request, merged |
| Banned-API analyzer, `IFileSystem` and `ISystemEnvironment` in place of direct calls, architecture tests, ADR 0014 | second pull request |

## Verified

| Check | Container | CI on Windows |
| --- | --- | --- |
| Build with zero warnings, format check | yes | first pull request: yes; second: by its own run |
| Tests | 388 passed, 9 skipped (6 need Windows, 3 need the published exe) | by the second pull request's run |
| Script tests (`scripts/tests/*.test.sh`) | yes | yes, under Git Bash |

Not exercised by any run before the merge: `watchdog.yml` and `moderation.yml` themselves, which start only from the
default branch (cron, push to `main`, issue events).

## Deviations from the plan

- `.gitattributes` keeps `* text=auto` without `eol=lf`. With an LF working tree on Windows, `dotnet format` with the
  default `.editorconfig` asks for CRLF where it re-wraps a line, and the format check fails.
- Repository settings can't be changed from a Claude session; the author turned on auto-merge and branch deletion.

## Left for the author

- A manual test of one write and `undo_last_change`, and of `ScrivenerMcp.exe update --check`, on a build that has
  the second pull request: the file system calls of the writer and the updater now go through `IFileSystem`.
- When the repository becomes public: rulesets for `main` and release tags with required checks, secret scanning and
  push protection, CodeQL in Health, private vulnerability reporting, and removing `GitHubToken` from the update
  instructions.
