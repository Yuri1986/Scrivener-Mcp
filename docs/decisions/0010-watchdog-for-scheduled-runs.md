# 0010 — A watchdog for the scheduled runs

- Date: 2026-12-25
- Status: decided by the author (2026-12-25)

## Context

A scheduled run that fails opens its own issue. A run that never starts can't. GitHub turns scheduled workflows off in a repository without activity, and its cron sometimes drops runs.

## Decision

- `watchdog.yml` runs every 6 hours and after every push to `main`. When Nightly or Health has had no run named "<Name> (scheduled)" for 48 hours, it opens one issue per workflow and closes it once such a run starts again (`scripts/ci/scheduled-watchdog.sh`).

## Why

- The check runs after a push too, so it doesn't depend only on the cron it watches.

## Consequences

- The run names "Nightly (scheduled)" and "Health (scheduled)" are a contract between those workflows and the watchdog.
