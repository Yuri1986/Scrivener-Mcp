# 0001 — The .slnx solution format

- Date: 2026-12-21
- Status: decided by the author (2026-12-21)

## Context

The repository needs one solution file that both the Linux container and CI on Windows build.

## Decision

- One `ScrivenerMcp.slnx` at the repository root, with central package management (`Directory.Packages.props`), a shared `Directory.Build.props` and a `global.json` that pins the SDK and the test runner.
- Projects target `net10.0`, not `net10.0-windows`; `RuntimeIdentifier` (`win-x64`) is set only when publishing.

## Why

- `.slnx` is the .NET 10 default and is plain XML, so changes to it are readable in a pull request.
- A portable target framework lets most tests run in the container, where the code is written.

## Consequences

- Windows-only code sits behind an interface, in an implementation marked `[SupportedOSPlatform("windows")]`; the platform analyzer (CA1416) is on.
