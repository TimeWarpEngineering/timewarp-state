# Review framework — task 177

**Date:** 2026-12-11
**Host task:** kanban/in-progress/177-bump-version-to-12-0-0-beta-23/
**Diff scope:** branch `task/177-bump-version-to-12-0-0-beta-23` vs `master` (three-dot). Product files: `source/Directory.Build.props`, `documentation/release-notes/release12.0.0-beta.23.md`, `documentation/release-notes/toc.yml`. Kitchen move of `task.md` is in the same diff.
**Plan / brief:** Bump `<Version>` to `12.0.0-beta.23` and add release notes for what merged since `v12.0.0-beta.22`. Do not cut the release.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** grok session 01a262a0-5b13-7371-b8b0-52831ee54768 (2026-12-11)

## Budget (by-diff)

- Lines changed: 151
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
