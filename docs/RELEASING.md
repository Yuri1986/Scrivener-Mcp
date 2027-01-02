# Releases and workflows

| Workflow | When | What it does |
| --- | --- | --- |
| CI | PR and push to `main` | the full tests on Windows |
| Nightly | daily at 02:35 UTC (dispatcher), manually | a developer build if the server has changed |
| Health | daily at 05:45 UTC (dispatcher), manually, a PR that changes packages | package vulnerabilities and licenses, links |
| Release | manually | a candidate (rc) or a stable version |
| Watchdog | every 6 hours, push to `main` | opens an issue when Nightly or Health has had no scheduled run for 48 hours |
| Wiki | push to `main` that changes `docs/wiki/`, manually | publishes the user guide to the GitHub wiki ([ADR 0019](decisions/0019-user-guide-in-the-wiki.md)) |
| Moderation | issues and comments by people outside the project | hides download-and-run lures as spam and alerts the owner |
| Package | from Nightly and Release, a PR that changes how the package is built | tests, publishing the exe, end-to-end tests on that exe, zip |

The author's self-hosted dispatcher starts the daily Nightly and Health through GitHub's `workflow_dispatch` API, on `main` with `scheduled=true` ([ADR 0020](decisions/0020-dispatcher-for-nightly-and-health.md)). The times are set in the dispatcher.
A run started by hand leaves `scheduled` off, so it opens no issues and the watchdog doesn't count it.
CodeQL has no workflow file here: GitHub's default setup runs it on pull requests, on pushes to `main` and weekly ([ADR 0021](decisions/0021-codeql-default-setup.md)).
The watchdog runs on GitHub's cron, which can be hours late. That does no harm, because it looks back 48 hours.

## Versions

| Kind | Tag | Released by |
| --- | --- | --- |
| stable | `v1.0.0` | Release, kind `stable` |
| candidate | `v1.0.0-rc.1` | Release, kind `rc`; the number is chosen for you |
| developer | `v1.0.1-dev.1` | Nightly |

The number of a developer build follows from the tags: after stable `1.0.0` it is `1.0.1-dev.N`, and when a higher candidate exists, that candidate's `X.Y.Z`.
To start a new version before its first candidate, run Nightly manually with `next_version`.

`server_status` shows the version. A local build has `0.0.0-local`.

## How to release a version

1. Actions → Release → Run workflow on `main`: version `1.0.0`, kind `rc`.
2. Check the candidate manually ([MANUAL-TEST.md](MANUAL-TEST.md)). CI has neither Scrivener nor Claude Desktop.
3. Run Release again with the same version and the kind `stable`.

The tag and the release are created only after the tests. A release contains `ScrivenerMcp-<version>-win-x64.zip` and `SHA256SUMS.txt`.
A stable release deletes the `rc` and `dev` releases and tags it supersedes.

## Updating on the user's side

`ScrivenerMcp.exe update` and `install_update` (wiki, [Updating](https://github.com/Yuri1986/scrivener-mcp/wiki/Updating)) rely on the tag `v<version>`, the prerelease flag, the names
`ScrivenerMcp-<version>-win-x64.zip` and `SHA256SUMS.txt`, the file `ScrivenerMcp.exe` in the root of the zip, and the `--version` argument.
Changing any of these cuts already installed versions off from updates. A release without all its files is skipped.
The server shows the release notes up to the `## Installation` heading.

## When something fails

Scheduled runs open an issue, one per check, and close it after the next successful run.
After a red night there is no new release, and the next night tries again. Manual runs do not create issues.

The exe is not signed.
