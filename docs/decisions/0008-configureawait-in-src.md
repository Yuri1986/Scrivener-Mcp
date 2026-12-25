# 0008 — ConfigureAwait(false) on every await under src

- Date: 2026-12-25
- Status: decided by the author (2026-12-25)

## Context

`Scrivener.Core` and `Scrivener.Wiki` are libraries, and the server has no synchronization context to return to.

## Decision

- `src/.globalconfig` raises CA2007 to a warning for every project under `src`; `TreatWarningsAsErrors` makes it an error.
- The tests are not covered.

## Why

- A global analyzer config enforces the rule without editing `.editorconfig`.

## Consequences

- Every `await` under `src` ends with `.ConfigureAwait(false)`, or the build fails.
