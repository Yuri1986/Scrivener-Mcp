# 0007 — Own updater from GitHub Releases

- Date: 2026-12-24
- Status: decided by the author (2026-12-24)

## Context

The server is one exe that the author copies into a folder. Updating it by hand means finding the release, unpacking it and replacing a file that Claude Desktop keeps running. Rule 6 of CLAUDE.md forbids network access.

## Decision

- The server updates itself from this repository's Releases, as the single exception to the no-network rule.
- Always available in a terminal: `ScrivenerMcp.exe update`, `update --check`, `update <version>`, `rollback`.
- Opt-in inside the server: `CheckForUpdates=true` adds the `install_update` tool and a note about new versions. `UpdateChannel` (`stable`, `rc`, `dev`) picks the kinds.
- The download is checked against `SHA256SUMS.txt` and run as a trial before anything is replaced; the previous exe stays as `ScrivenerMcp.previous.exe`.
- The repository address is a constant in the code, and `GitHubToken` never appears in logs, messages or tool results.

## Why

- A general update framework would add an installer and a feed for a single file.
- Off by default keeps the promise that the server opens no connection unless asked.

## Consequences

- What installed versions rely on (tag format, asset names, `--version`) is listed in `docs/RELEASING.md` and must not change.
- The exe is not signed, so the checksum detects damage, not tampering.
