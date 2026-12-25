# 0013 — CODEOWNERS, the pull request template and Dependabot

- Date: 2026-12-25
- Status: decided by the author (2026-12-25)

## Context

The repository has one owner today and will be public. Package and action versions otherwise move only when someone remembers.

## Decision

- `.github/CODEOWNERS` names the owner for every path. Code-owner review is not required, because Claude opens pull requests under the owner's account and an author can't approve their own pull request.
- `.github/pull_request_template.md` repeats the definition of done as checkboxes.
- `.github/dependabot.yml` opens weekly grouped pull requests for NuGet packages and GitHub Actions, with a 5-day cooldown. The SDK pin moves by hand.

## Why

- Grouped pull requests keep the number of CI runs low.

## Consequences

- A merged NuGet bump changes what ships, so the next Nightly publishes a developer build.
