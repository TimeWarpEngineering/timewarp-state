# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 16bb71ff7f418c3dce4e59427f1a25bebdb14c7d..c170ef1bd791e61933b477c7e094d84595b05ea7
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/ci-command.cs:14

Opportunity (documentation drift). `dev ci` now deletes refs on the shared origin, but the places that describe its behavior do not say so. Trigger (produced): every successful `dev ci` runs scripts/prune-ci-packages.ps1 after the note. The Design region of ci-command.cs still ends its order at 'the package ref, then the note'. The numbered 'What `dev ci` does' list in documentation/dev-ops/local-ci.md stops at step 5. The 30-day window and the reason for it are recorded only in the kitchen's work.md. Impact: when an older pull request misses the fast path with 'no refs/ci-packages/<tree> on origin', neither the code's Design region nor the doc explains that the ref expired or that a full CI run is the expected fallback. Fix: in the ci-command.cs Design region, add that pruning runs last and only after the note is published, that it deletes refs whose package commit is older than 30 days and keeps the current tree, why 30 days was chosen, and that a cleanup failure only warns and leaves exit code 0. Add a matching step 6 to local-ci.md, including that a pruned ref makes the gate miss and CI run in full. Recurrence: none proposed; this is judgment that code cannot check.

## Reviewer summary

I reviewed task 227 at c170ef1b against its merge base 16bb71ff. The code does what the task asks, and I found no correctness bugs. One suggestion is open (M1): the new automatic deletion of package refs on origin is missing from the `dev ci` documentation and Design region.

What I checked:
- **Push filter:** it gains the four named inputs and remains an allowlist, not `paths-ignore`. A test compares it with `ReleaseGuard.FindShippingPath`.
- **Release error:** it now names the manual merge-mode run. `workflow.yml` accepts that command, and `merge` is its default mode.
- **Package ref cleanup:** it covers the whole `refs/ci-packages` namespace and deletes by commit age. It keeps the current tree and uses an explicit lease for each ref. A cleanup failure only prints a warning.
- **Goal restatement:** it matches the task, so there is no misread to record.

I ran no build, test or audit; I relied on the implementer's recorded results, which cover the change. The record says no live cleanup was run, so I ran one targeted, read-only check of the script's filtered fetch against the real origin. It worked in 1.2 seconds and used 120 KB. It read 62 refs, 9 of them dated before the 30-day cutoff, so the first successful `dev ci` after this lands should delete about nine refs.

## Reviewer detail

fix pass needed for open findings M1
