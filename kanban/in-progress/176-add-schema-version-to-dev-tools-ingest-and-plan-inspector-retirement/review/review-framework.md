# Review framework — task 176

## Budget (by-diff)

- Lines changed: 562
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

**Date:** 2026-12-11
**Host task:** kanban/in-progress/176-add-schema-version-to-dev-tools-ingest-and-plan-inspector-retirement/
**Diff scope:** branch `task/176-add-schema-version-to-dev-tools-ingest-and-plan` vs `master` (merge-base). Product commit `55a3ae7b`. Kitchen commits `caaa6d96` and `df2f688e` are kanban only. The branch is one commit behind `master` (`58cf7141`, a zero-line kanban land); that commit does not touch product files.
**Plan / brief:** Add one shared integer `SchemaVersion` to `SpanIngestDocument` and `ManifestIngestDocument`, accept missing, 0, and 1 (and the previous integer once current is above 1), reject every other value with 400, keep unknown JSON fields ignored, make `InspectorCapture` the only definition of the span tag strings, and write the App and Hosting retirement plan. Do not delete those projects.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** implementer Claude session `df1b238e-c655-4ac5-b13f-d23b1437d687`; reviewer Grok session `01a26215-6377-7500-875b-9ba24c075c99`

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
