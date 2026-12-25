# 002 — Choose a side for each difference

2026-12-25 · asked by the author during the manual test of 1.0.0-rc.2: the server should list the differences between a
document and its wiki article and ask which side to take for each one, because sometimes the wiki is current, sometimes not.

## What changes

1. A tool `resolve_differences`: without choices it lists numbered differences, with choices it writes one common version
   to both sides in one transaction.
2. `ArticleDifferences` splits two versions of an article into differences and joins them by the choices. `WikiSync`
   stays the owner of the pair's state.
3. `WritePolicy` gets the operation `ResolveDifferences`, with the limits of a pull and a push together.
4. `pull_from_wiki` and `push_to_wiki` write nothing in a conflict; the `.conflict-` copies go away (ADR 0015).

## What stays as it is

- A pull and a push of a one-sided change, `force`, and the rule that the server never deletes articles.

## Verification

- Container and CI on Windows: tests for mixed and one-sided choices, a removed paragraph, the refusals and undo.
- The author: `docs/MANUAL-TEST.md`, stage 7, part 3, step 4.
