# Review framework — task 174

**Date:** 2026-12-09
**Host task:** kanban/in-progress/174-update-outdated-nu-get-packages/
**Diff scope:** branch `task/174-update-outdated-nu-get-packages` vs `master` (4 commits, 116 lines). Product delta is `Directory.Packages.props`, `documentation/release-notes/release12.0.0-beta.22.md`, `tests/timewarp-state-analyzer-tests/analyzer-test-factory.cs`, and `tests/timewarp-state-devtools-tests/packaged-devtools-app-tests.cs`, plus the task kitchen.
**Plan / brief:** Move the 14 outdated central package pins in `Directory.Packages.props` to the latest stable versions named in the task table, and keep hard-coded copies of those versions in agreement. See `## Goal (implementer restatement)` in `task.md`.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle grok session `01a25b0c-8ffe-7583-bff0-4d3cc084b9de` (max-turns 80). Implement oracle session `35ae636f-e127-4479-b06e-defc220f6efa`.

## Budget (by-diff)

- Lines changed: 116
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
