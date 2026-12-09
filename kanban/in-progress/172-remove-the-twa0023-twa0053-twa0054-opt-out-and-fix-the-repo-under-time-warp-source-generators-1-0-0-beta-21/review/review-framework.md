# Review framework

## Budget (by-diff)

- Lines changed: 19847
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Scope (task 172)

**Date:** 2026-12-09
**Host task:** kanban/in-progress/172-remove-the-twa0023-twa0053-twa0054-opt-out-and-fix-the-repo-under-time-warp-source-generators-1-0-0-beta-21/
**Diff scope:** branch `task/172-remove-the-twa0023-twa0053-twa0054-opt-out-and-fix` vs `master` (`git diff master...HEAD`, 554 files, through commit 343ab861)
**Plan / brief:** `## Goal (implementer restatement)` and `## Description` in task.md. The change removes the three `severity = none` lines, renames identifiers to the type stem (TWA0023), moves comments into Purpose, Design, or Open Questions regions (TWA0053), and removes task numbers and dates from region text (TWA0054).
**Effort:** 3, general axis only
**Reviewer roster:** general. The diff was split into four read-only slices, each read by a helper (core libraries; generator, analyzer, and DevTools; tests other than the test app; test app, samples, dev CLI, and scripts). The orchestrator checked the key claims and merged the results into `round-N/general.md`.
**Session IDs:** review oracle, Claude Opus 5.5 (claude-opus-5-5), headless `ganda task work` review node

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
