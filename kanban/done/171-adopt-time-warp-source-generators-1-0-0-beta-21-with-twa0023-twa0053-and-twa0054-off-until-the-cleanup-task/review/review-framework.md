# Review framework — task 171

**Date:** 2026-12-07
**Host task:** kanban/in-progress/171-adopt-time-warp-source-generators-1-0-0-beta-21-with-twa0023-twa0053-and-twa0054-off-until-the-cleanup-task/
**Diff scope:** branch `task/171-adopt-time-warp-source-generators-1-0-0-beta-21` vs `master` (three-dot). Product commit `76cf4cb7`. Files: `.editorconfig`, `Directory.Packages.props`, `.timewarp/suppression-baseline.json`, and the kanban move of this task. The branch is 1 commit behind master (`d07cd53a` land kanban 171); that commit does not touch those product files.
**Plan / brief:** `## Goal (implementer restatement)` in `task.md`: pin `TimeWarp.SourceGenerators` at 1.0.0-beta.21, turn TWA0023, TWA0053, and TWA0054 off in one `.editorconfig` block that names task 172, and do not fix those findings in source.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** implementer 03b6fbdf-8138-446b-bd44-b71cbdbae2dc; fix-pass implementer 1b44c256-c0ac-47f3-aa7c-ac3d7477594d; round 1 reviewer grok 5e7e56d0-bf4c-4dcf-82c8-575658b33088 (GANDA_SESSION 935934); round 2 reviewer grok GANDA_SESSION 1003399; walk 8d1c1a1644b218feb053f0387f9800dd

## Budget (by-diff)

- Lines changed: 894
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)
- Round 1 budget, before this re-review: 180 lines, effort 1, turn cap 80. That round stays in `review/round-1/`.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

**Date:** 2026-12-07
**Diff scope:** branch `task/171-adopt-time-warp-source-generators-1-0-0-beta-21` vs `master` (three-dot), re-review after the open-pr fix pass. Product commits since round 1's `76cf4cb7`: `de760b81` (`ganda repo audit --fix`: shell git hooks, Amuru beta.12, Nuru and DevCli beta.20, Terminal beta.6, avatar split, suppression-baseline rows for the deleted hook files) and `1aa548d4` (DevCli beta.20 member renames in `release-pipeline.cs` and `ci-artifact-service.cs`). Commits after `1aa548d4` are kanban only. The recorded CI tree is `0f65a050`, the tree of `1aa548d4`.
**Roster:** general (effort 3, by-diff). No specialist axes.
