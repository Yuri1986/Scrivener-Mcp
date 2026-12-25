# 0009 — Unused usings fail the build

- Date: 2026-12-25
- Status: decided by the author (2026-12-25)

## Context

The default `.editorconfig` leaves IDE0005 (unnecessary using directive) hidden, so neither the build nor `dotnet format --severity info` reports it.

## Decision

- The repository-root `.globalconfig` sets `dotnet_diagnostic.IDE0005.severity = warning`, which `TreatWarningsAsErrors` turns into an error in every project.
- `GenerateDocumentationFile=true` stays in `Directory.Build.props`, because IDE0005 needs it; CS1591 is suppressed.

## Why

- One file at the root covers every current and future project.

## Consequences

- A leftover using after a refactoring fails the build; the cleanup removes it.
