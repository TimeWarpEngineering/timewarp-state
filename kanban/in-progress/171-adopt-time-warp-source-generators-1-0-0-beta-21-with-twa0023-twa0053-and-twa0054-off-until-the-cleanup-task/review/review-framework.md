# Review framework — task 171

**Date:** 2026-12-07
**Host task:** kanban/in-progress/171-adopt-time-warp-source-generators-1-0-0-beta-21-with-twa0023-twa0053-and-twa0054-off-until-the-cleanup-task/
**Diff scope:** branch `task/171-adopt-time-warp-source-generators-1-0-0-beta-21` vs `master` (three-dot). Product commit `76cf4cb7`. Files: `.editorconfig`, `Directory.Packages.props`, `.timewarp/suppression-baseline.json`, and the kanban move of this task. The branch is 1 commit behind master (`d07cd53a` land kanban 171); that commit does not touch those product files.
**Plan / brief:** `## Goal (implementer restatement)` in `task.md`: pin `TimeWarp.SourceGenerators` at 1.0.0-beta.21, turn TWA0023, TWA0053, and TWA0054 off in one `.editorconfig` block that names task 172, and do not fix those findings in source.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** implementer 03b6fbdf-8138-446b-bd44-b71cbdbae2dc; reviewer grok 5e7e56d0-bf4c-4dcf-82c8-575658b33088 (GANDA_SESSION 935934, walk 8d1c1a1644b218feb053f0387f9800dd)

## Budget (by-diff)

- Lines changed: 180
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
