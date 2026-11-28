# Round 1 — merged findings
**Date:** 2026-11-29
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: nit — Status: wontfix
- File: documentation/release-notes/toc.yml:1
- Description: No `release12.0.0-beta.20.md` or toc entry, unlike the beta.18 and beta.19 bumps.
- Suggestion: add a one-paragraph note and toc entry, or settle the expectation in the wave release brief.
- Source: general
- Disposition notes: wontfix — decided by the review oracle (orchestrator). The brief scopes this PR to one
  version bump, no repo rule requires notes, and nothing shipped since beta.19 is consumer-facing (Purpose
  comments in static JS and dev-only pins). A fix pass for a cosmetic docs entry costs more than it buys.

## Duplicates / conflicts

- None (single reviewer).

## Evidence

- No screenshots were listed for this review; none under `evidence/`. Nothing to view.

## Verified record

- Diff read: `<Version>12.0.0-beta.20</Version>`, hyphen suffix, single literal; no other `12.0.0-beta.20`
  literal introduced.
- Dev pin moves match the `## Session` audit-fix note and are audit policy.
- `## Results` covers build (rerun after pins), dev CLI self-install, check-version, and audit. Tests are
  left to CI with a stated reason (Fixie projects). Adequate for a version-only change.
- No gates were run by the reviewer.
