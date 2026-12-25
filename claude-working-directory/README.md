# claude-working-directory

Where Claude sessions keep the reasoning behind a change, so it stays in the history.

- `plans/`: one plan per feature or larger change, written before the code, as `NNN-short-name.md`, numbered in the
  order they are written. A plan says what will change, why, and how it will be verified. A change of direction gets a
  new plan.
- `reports/`: one report per finished plan, with the plan's number and name: what was done, what was verified where
  (container, CI on Windows, the author's manual test) and what stayed open.
- `scratch/`: git-ignored, for throwaway files.

Plans and reports follow the repository's rules: English, synthetic content only, no real paths or names.
