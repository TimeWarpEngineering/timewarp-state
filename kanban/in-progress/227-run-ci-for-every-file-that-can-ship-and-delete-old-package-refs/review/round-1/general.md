# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 16bb71ff7f418c3dce4e59427f1a25bebdb14c7d..c170ef1bd791e61933b477c7e094d84595b05ea7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tools/dev-cli/endpoints/ci-command.cs:14

Opportunity (documentation drift). `dev ci` now deletes refs on the shared origin, but the places that describe its behavior do not say so. Trigger (produced): every successful `dev ci` runs scripts/prune-ci-packages.ps1 after the note. The Design region of ci-command.cs still ends its order at 'the package ref, then the note'. The numbered 'What `dev ci` does' list in documentation/dev-ops/local-ci.md stops at step 5. The 30-day window and the reason for it are recorded only in the kitchen's work.md. Impact: when an older pull request misses the fast path with 'no refs/ci-packages/<tree> on origin', neither the code's Design region nor the doc explains that the ref expired or that a full CI run is the expected fallback. Fix: in the ci-command.cs Design region, add that pruning runs last and only after the note is published, that it deletes refs whose package commit is older than 30 days and keeps the current tree, why 30 days was chosen, and that a cleanup failure only warns and leaves exit code 0. Add a matching step 6 to local-ci.md, including that a pruned ref makes the gate miss and CI run in full. Recurrence: none proposed; this is judgment that code cannot check.

## Reviewer notes

Scope: the full diff from 16bb71ff to c170ef1b, plus the code it reaches: ReleaseGuard.FindShippingPath, the artifact source walk, ci-fast-path-gate.ps1, the pre-push hook, local-ci.md, releasing.md, and the source review's dispositions for RR-delivery-08 and RR-delivery-12.

Push filter: `.editorconfig`, `BannedSymbols.txt`, `.config/**` and `.tools/**` are added and the explicit allowlist is kept, as the task requires. The new test parses the real workflow file and compares representative inputs, plus the dev.jsonc buildPaths, with FindShippingPath. It would fail if any of the four entries were removed. Its input list is written by hand, so a new kind of root build file would not be caught. That is acceptable because the task keeps docs-only paths out of the filter on purpose, so the filter and the guard cannot be identical.

Release message: the added command matches the workflow_dispatch inputs, and the existing walk tests already treat a workflow_dispatch run as a candidate.

Cleanup: the script fetches only commits into a temporary bare repository, accepts only 40-hex ref names, skips the current tree and fresh refs, and deletes with one explicit lease per ref, so a ref refreshed by a concurrent run is not lost. It runs only after the package ref and the note are both published, and a non-zero exit only warns. A missing ref already makes the gate fall back to full CI. The pre-push hook source does not refuse these deletions on a task branch.

Targeted command: a read-only `git fetch --filter=tree:0` of refs/ci-packages/* from origin into a temporary bare repository, because the record says no live cleanup was run and the test uses a local origin. It succeeded in 1.2 seconds and read 62 refs, 9 of them dated before the 30-day cutoff. The deleting push was not run against the real origin.

Recorded results cover the build, both changed test files and the audit. The goal restatement matches the task. Conclusion: no correctness findings; one open suggestion (M1) to record the new cleanup step in the Design region and local-ci.md.
