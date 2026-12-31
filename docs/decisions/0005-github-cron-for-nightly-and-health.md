# 0005 — GitHub's cron starts Nightly and Health

- Date: 2026-12-24
- Status: decided by the author (2026-12-24), superseded by [ADR 0020](0020-dispatcher-for-nightly-and-health.md) (2026-12-31)

## Context

Nightly and Health need a daily start. GitHub's cron can be hours late or drop a run. The author's application repository uses a self-hosted dispatcher instead.

## Decision

- `nightly.yml` and `health.yml` use GitHub's `schedule` trigger, off the full hour, in UTC.
- Both also accept `workflow_dispatch` with `scheduled=true`, and name a scheduled run "<Name> (scheduled)" either way, so an external scheduler can take over without other changes.

## Why

- For these runs only the state of `main` counts, not the time of day, so a late start does no harm.
- No extra machine, token or account to maintain.

## Consequences

- A schedule that stops firing is noticed by the watchdog (ADR 0010).
- If late runs ever matter, switch to the external scheduler and remove the `schedule` blocks.
