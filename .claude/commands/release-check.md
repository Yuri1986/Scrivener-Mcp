---
description: Check that the repository is ready for a release
---
Check release readiness for the version given in $ARGUMENTS (for example `1.2.0` or `1.2.0-rc.1`; developer builds
are automatic), without tagging or pushing.

1. Confirm the working tree is clean and on an up-to-date `main` (`git fetch`, `git status`).
2. Confirm `$ARGUMENTS` is `X.Y.Z` or `X.Y.Z-rc.N` and that the tag `v$ARGUMENTS` doesn't exist yet
   (`git ls-remote --tags origin`).
3. Run the Definition of done from CLAUDE.md: build with 0 warnings, `dotnet format --verify-no-changes --severity info`,
   cleanup leaves no diff, tests pass.
4. Read `.github/workflows/package.yml` and `docs/RELEASING.md`, "Updating on the user's side", and confirm that what
   installed versions rely on is unchanged: the asset names `ScrivenerMcp-<version>-win-x64.zip` and `SHA256SUMS.txt`,
   `ScrivenerMcp.exe` in the root of the zip, and the `--version` argument.
5. Run the script tests in `scripts/tests/`.
6. List what `docs/MANUAL-TEST.md` still asks the author to check for the changes since the last release.
7. Report go / no-go. Releasing is the author's step: Actions → Release → Run workflow on `main` with the version's
   `X.Y.Z` and its kind (`stable` or `rc`); the run numbers the candidate itself.
