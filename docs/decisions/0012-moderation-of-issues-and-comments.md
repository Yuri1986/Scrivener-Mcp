# 0012 — Moderation of issues and comments

- Date: 2026-12-25
- Status: decided by the author (2026-12-25)

## Context

Public repositories get comments that lure readers into running download-and-run commands. The repository will be public.

## Decision

- `moderation.yml` checks issues and comments by people outside the project against `scripts/ci/moderation/rules.js`. A matching comment is hidden as spam, a matching issue is closed and locked, and the owner gets one alert issue per author, labelled `moderation`, that links to the item without quoting it.
- Strong rules act alone; weak rules need two distinct hits. Links into this repository are ignored.
- The rules are tested in CI (`scripts/tests/moderation.test.sh`).

## Why

- Hidden, not deleted, keeps the evidence for a report to GitHub.

## Consequences

- This is clean-up after the fact: GitHub sends notification e-mails before the workflow runs. The defence against a wave is a temporary interaction limit in the repository settings.
