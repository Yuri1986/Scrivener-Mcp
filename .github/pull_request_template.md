## Summary

<!-- What changes and why, in a few sentences. -->

## Linked issue

<!-- "Fixes #123" closes the issue on merge; "Part of #123" doesn't. Write "None" if there is none. -->

## Tests

<!-- The tests added or changed, what you ran, and what still needs CI on Windows or the author's manual test. -->

## Definition of done (CLAUDE.md)

- [ ] Builds with zero warnings.
- [ ] `dotnet format --verify-no-changes --severity info` passes, and a cleanup run produces no diff.
- [ ] New code has tests; a bug fix has a test that fails without it.
- [ ] None of the inviolable rules is weakened, and every write still goes through `WritePolicy`.
- [ ] No unapproved SOLID exception, and no new guardrail allow-list entry or RS0030 suppression without approval.
- [ ] One type per file, no primary constructors, `ConfigureAwait(false)` on every `await` under `src`.
- [ ] `docs/spec.md`, `docs/wiki/` and the other docs are updated if behaviour changed.
- [ ] What needs the author's local check is said plainly.
