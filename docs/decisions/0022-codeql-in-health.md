# 0022 — CodeQL runs in Health again

- Date: 2027-01-02
- Status: decided by the author (2027-01-02), supersedes [ADR 0021](0021-codeql-default-setup.md)

## Context

CodeQL moved from Health to GitHub's default setup. Default setup scans pull requests, but it gives up the daily scan, the issue opened when CodeQL doesn't run, and the configuration kept in the repository.

## Decision

- The `codeql` job of `health.yml` runs CodeQL for C# and GitHub Actions, as before ADR 0021.
- GitHub's default setup for CodeQL stays off.

## Why

- A scan that stops working opens its own issue, so it can't go unnoticed.
- The daily scan applies new CodeQL rules to unchanged code within a day.
- The configuration is a file that a pull request changes and reviews.

## Consequences

- Pull requests are not scanned, except those that start Health. A finding shows up in the next daily run, after the merge.
- The JavaScript in `scripts/` is not scanned.
- Turning default setup on breaks this: GitHub rejects the results of the job and disables `health.yml`. That happened on 2027-01-02, even though the job was already removed. To recover, turn default setup off and enable Health again in the Actions tab.
