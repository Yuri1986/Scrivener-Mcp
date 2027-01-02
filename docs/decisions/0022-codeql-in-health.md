# 0022 — CodeQL runs in Health again

- Date: 2027-01-02
- Status: decided by the author (2027-01-02), supersedes [ADR 0021](0021-codeql-default-setup.md)

## Context

CodeQL moved from Health to GitHub's default setup. Default setup scans pull requests, but it gives up the daily scan, the issue opened when CodeQL doesn't run, and the configuration kept in the repository.

## Decision

- The `codeql` job of `health.yml` runs CodeQL for C# and GitHub Actions, as before ADR 0021: in the daily run and in a manual one.
- It also runs on a pull request that changes C# code, packages or workflows, and on every push to `main`. The other checks of Health run on a pull request only when it changes packages or Health itself.
- GitHub's default setup for CodeQL stays off.

## Why

- A finding shows up before the merge.
- A scan that stops working opens its own issue, so it can't go unnoticed.
- The daily scan applies new CodeQL rules to unchanged code within a day.
- The configuration is a file that a pull request changes and reviews.

## Consequences

- The push to `main` gives GitHub the results it compares a pull request with.
- The CodeQL checks are not required, so a finding doesn't block a merge.
- The JavaScript in `scripts/` is not scanned.
- Turning default setup on breaks this: GitHub rejects the results of the job and disables `health.yml`. That happened on 2027-01-02, even though the job was already removed. To recover, turn default setup off and enable Health again in the Actions tab.
