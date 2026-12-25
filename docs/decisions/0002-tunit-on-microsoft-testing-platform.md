# 0002 — TUnit on Microsoft.Testing.Platform

- Date: 2026-12-25
- Status: decided by the author (2026-12-25)

## Context

The tests started on xUnit v3. The author's other repositories use TUnit, and the test layout was already being aligned with them (`<Concern>/When…/For…`).

## Decision

- All test projects use TUnit on Microsoft.Testing.Platform (`global.json`, `test.runner`).
- Tests that need Windows carry `[RunOn(OS.Windows)]` and are reported as skipped elsewhere.
- A sequence whose order matters is compared with `IsEquivalentTo(expected, CollectionOrdering.Matching)`, because `IsEquivalentTo` alone ignores the order.
- CA1822 is off in test projects: TUnit test methods must be instance methods, and `dotnet format` would otherwise make them static.

## Why

- One test framework across the author's repositories means one set of conventions, helpers and CI flags.
- TUnit is free and open source.

## Consequences

- CI writes TRX with `--report-trx`; a single class is selected with `--treenode-filter`.
- `docs/testing.md` describes the layers and how to run them.
