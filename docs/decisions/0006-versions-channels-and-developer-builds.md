# 0006 — Versions, channels and developer builds

- Date: 2026-12-24
- Status: decided by the author (2026-12-24)

## Context

The server needs releases the author can install and roll back, and builds of `main` for testing changes before a release.

## Decision

- Three kinds of release, all made by workflows: stable `vX.Y.Z` and candidate `vX.Y.Z-rc.N` by the Release workflow, developer `vX.Y.Z-dev.N` by Nightly, only when what ships has changed and every test passed.
- SemVer ordering: dev < rc < stable for the same `X.Y.Z`. Numbers are computed from the existing tags (`scripts/ci/versions.sh`); nobody types `rc.N`.
- Nothing is tagged before the tests pass on the tested commit. A stable release prunes the candidates and developer builds it supersedes.
- The first release line is 1.0.0; there is no 0.x series.

## Why

- One path to a release means the tested file is the released file.
- Computed numbers remove a class of mistakes.

## Consequences

- `docs/RELEASING.md` holds the steps. `scripts/ci/*.sh` hold the logic, each with a test in `scripts/tests/`.
