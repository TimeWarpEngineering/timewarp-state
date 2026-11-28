# Review framework

## Budget (by-diff)

- Lines changed: 57
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Review framework — task 168

**Date:** 2026-11-29
**Host task:** kanban/in-progress/168-release-pending-in-time-warp-engineering-timewarp-state/
**Diff scope:** branch `task/168-release-pending-in-time-warp-engineering-timewarp` vs `master` (commits 2b9d794f, 23a121f2; product files `source/Directory.Build.props`, `Directory.Packages.props`)
**Plan / brief:** wave-minted release bump, `<Version>` 12.0.0-beta.19 → 12.0.0-beta.20, plus `ganda repo audit --fix` dev-only pin moves
**Effort:** 1 (general only)
**Reviewer roster:** general (review oracle, Claude Opus 5.5)
**Session IDs:** review oracle session not exposed by the harness

### Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- No full build, test run, audit, or hooks; those belong to the implementer record, the host audit node, and CI
- Prior rounds are immutable; new work goes in `round-(N+1)/`
