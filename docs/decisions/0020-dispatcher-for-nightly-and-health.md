# 0020 — A dispatcher starts Nightly and Health

- Date: 2026-12-31
- Status: decided by the author (2026-12-31), supersedes [ADR 0005](0005-github-cron-for-nightly-and-health.md)

## Context

GitHub's cron started Nightly and Health about seven to eight hours late (2026-12-30 and 2026-12-31). The author already runs a self-hosted dispatcher that starts the same workflows in another repository.

## Decision

- The dispatcher starts `nightly.yml` and `health.yml` every day through the `workflow_dispatch` API, on `main` with `scheduled=true`.
- Both workflows have no `schedule` trigger.
- `watchdog.yml` stays on GitHub's cron and on pushes to `main`.

## Why

- The runs start on time, and one place holds the schedule of both repositories.
- With both triggers each workflow would run twice a day.
- A watchdog started by the dispatcher would stop together with it.

## Consequences

- The daily runs depend on the dispatcher's machine and on its token (Actions: read and write), which can expire. The watchdog (ADR 0010) opens an issue after 48 hours without a scheduled run.
- `scheduled=true` is what names a run "<Name> (scheduled)" and lets it maintain the failure issues.
- The dispatcher's configuration and token are kept outside this repository.
- To go back to GitHub's cron, restore the `schedule` triggers and the `github.event_name == 'schedule'` conditions.
