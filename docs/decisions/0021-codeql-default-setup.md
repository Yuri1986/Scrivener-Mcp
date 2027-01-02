# 0021 — CodeQL runs from GitHub's default setup

- Date: 2027-01-02
- Status: decided by the author (2027-01-02), superseded by [ADR 0022](0022-codeql-in-health.md) (2027-01-02)

## Context

CodeQL ran as a job of the daily Health workflow. A pull request didn't run it, so a finding showed up only after the merge. GitHub also offers a default setup, which is turned on in the repository settings and needs no workflow file. The two don't work together: with default setup on, GitHub rejects CodeQL results uploaded by a workflow.

## Decision

- CodeQL runs from GitHub's default setup, for C#, GitHub Actions and the JavaScript in `scripts/`.
- No workflow in this repository runs `github/codeql-action`.

## Why

- Default setup scans pull requests to `main` and pushes to `main`, and once a week it scans without a change.
- GitHub chooses the languages and keeps the action's version up to date.

## Consequences

- The configuration is in the repository settings (Advanced Security → CodeQL analysis), not in a file, so a pull request can't change or review it.
- The daily scan becomes a weekly one. GitHub stops the weekly scan after six months without a push or a pull request.
- Pull requests from forks are not scanned. Their code is scanned after the merge, by the push to `main`.
- A CodeQL run that fails opens no "Health: ..." issue. It shows in the Actions tab and on the tool status page of code scanning.
- Turning default setup on can disable a workflow file that GitHub knows as the source of CodeQL results. Health was that file, so after turning it on, check in the Actions tab that Health is still enabled.
- To go back, turn default setup off first, then restore the `codeql` job.
