---
description: Build and run every test project
---
Run the test suite on this machine and report the result.

1. `dotnet build ScrivenerMcp.slnx` must end with 0 warnings and 0 errors.
2. `dotnet test --solution ScrivenerMcp.slnx --no-build`
   - Outside Windows, tests marked `[RunOn(OS.Windows)]` are reported as skipped. That is expected; CI on
     `windows-latest` is the only authoritative run.
   - The tests of the published exe are skipped unless `SCRIVENER_E2E_EXE` points to one (the package workflow sets it).
3. Run the script tests: `for t in scripts/tests/*.test.sh; do "$t"; done`.
4. Report the totals per project. For failures, re-run only the failing project while fixing.
5. Say plainly what still needs CI on Windows or the author's manual test (`docs/MANUAL-TEST.md`).
