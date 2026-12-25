# 0004 — CI on Windows only

- Date: 2026-12-23
- Status: decided by the author (2026-12-23)

## Context

The server ships only for Windows, and part of its behaviour (file locks, long paths, process detection, replacing a running exe) exists only there. A Linux job repeated what the cloud container already runs before every push.

## Decision

- The tests, the format checks and the package run on `windows-latest` only. It is the only authoritative source on whether a change works.
- Helper jobs that need no Windows (links, licences, vulnerable packages, the watchdog, moderation) run on `ubuntu-latest`.
- The Linux container is where code is written and where the system-independent tests run before a push.

## Why

- One job to watch, and no false confidence from a green Linux job for Windows-only behaviour.

## Consequences

- A change that depends on Windows or Scrivener is not verified until CI passes, and where it applies, until the author's manual test (`docs/MANUAL-TEST.md`).
- This differs on purpose from the author's application template, which builds on two systems.
