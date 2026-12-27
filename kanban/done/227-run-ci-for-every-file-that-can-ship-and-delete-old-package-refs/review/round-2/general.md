# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c170ef1bd791e61933b477c7e094d84595b05ea7..0767e18caad88cc5b2f67694036485a289ccb033
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/endpoints/ci-command.cs:14

Opportunity (documentation drift). `dev ci` deletes old package refs on the shared origin, but the Design region of ci-command.cs and the step list in documentation/dev-ops/local-ci.md did not say so. Fixed in 2b5fe605: the Design region and the new step 6 both state that cleanup runs only after the note is published, the 30-day limit and its reason, that the current tree is kept, that a pruned ref means a full CI run, and that a cleanup failure only warns and leaves exit code 0. Checked against PrunePackageRefsAsync, scripts/prune-ci-packages.ps1 and scripts/ci-fast-path-gate.ps1.

## Reviewer notes

Scope: the changes from c170ef1b to 0767e18c. Outside the kanban folder these are the Design comment in tools/dev-cli/endpoints/ci-command.cs and step 6 in documentation/dev-ops/local-ci.md; no executable code changed.

M1: I compared each statement in both texts with the code. PrunePackageRefsAsync is called only when WriteNoteAsync returns 0, and its exit code is not returned, so a cleanup failure only warns. The script uses a 30-day cutoff on the committer date and skips the current tree. ci-fast-path-gate.ps1 calls Write-Miss when the package ref is not on origin, and a miss runs the full pipeline. The old Design sentence said a note never points at packages the remote lacks. Pruning makes that untrue, and the fix replaced it with wording that holds.

Other text: I searched the repository for other mentions of refs/ci-packages, in workflow.yml, dev.jsonc, the gate script and the rest of local-ci.md. None of them is made wrong by the cleanup.

Record: work.md covers the fix pass with a build and an audit, and says no tests changed, which matches the diff. The goal restatement matches the task. No targeted command was needed.

Conclusion: M1 is fixed, there are no new findings, and the disposition is clean.
