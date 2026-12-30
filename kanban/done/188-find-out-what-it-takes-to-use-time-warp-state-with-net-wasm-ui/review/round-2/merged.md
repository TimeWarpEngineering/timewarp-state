# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 4ec1349da51f94e5512c48dad042441e00a30943..3717a2e2cd7b63d32999ec6561be9f3b75d108aa
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/verify-samples-command.cs:69

Violation. The NetWasm sample was pulled into verify-samples, and so into the normal CI pipeline. Fixed: project discovery now filters relative paths through SampleInputs.ShouldVerify, which excludes the netwasm/ folder and bin/obj segments before both the build loop and the smoke-test arguments. The Design region states the reason. Recurrence: ExcludeOnlyTheExperimentAndBuildOutputs in sample-inputs-tests.cs covers the exclusion, and also checks that netwasm-other and the mandatory samples stay included.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/188-find-out-what-it-takes-to-use-time-warp-state-with-net-wasm-ui/work.md:40

Opportunity. The recorded validation did not cover the change. Fixed: work.md now records scripts/test.cs (nine suites, 740 passed, two skipped) and ./bin/dev verify-samples (12 source and two packaged projects, trimmed publish and Chromium smoke checks). The project counts match the csproj files under samples/ once netwasm is excluded.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/188-find-out-what-it-takes-to-use-time-warp-state-with-net-wasm-ui/report/analysis.md:42

Opportunity. The report omitted the runtime type-name dependency. Fixed: it now has a runtime-evidence row for type names, notes in the persistence, telemetry and DevTools manifest rows, a lower-bound statement on the download figure, a names-on measurement, and generated name constants in follow-up card 3. The names-on module sizes (133,913 and 414,173 bytes) match the published files on disk, and the reported differences are correct.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/workflow/pipeline-console.cs:52

Opportunity. The release-pipeline change left stale Design text and unused outcome values. Fixed: RunStepAsync returns bool, StepOutcome is deleted with no remaining references in this repo's own code, and the Design region no longer mentions check-version or release-specific outcomes. The separate cancelled, threw and failed messages are kept.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: samples/overview.md:71

Opportunity. The samples index did not mention the new sample. Fixed: overview.md links samples/netwasm/readme.md, says the experiment stays outside the solution and CI including verify-samples, and names the toolchain license check. The ProjectReference sentence now covers only the other numbered samples.

## Evidence

- index.png
- readme.md

## Reviewer summary

Round 2 is clean. I reviewed the fix delta at 3717a2e2 (fix commit 3ceb473d) against the five round 1 findings. All five are fixed, and I found no new defects.

- M1 (bug): `verify-samples` now filters projects through `SampleInputs.ShouldVerify`. The NetWasm project no longer reaches the build loop or the smoke-test arguments. A unit test covers the filter.
- M2: `work.md` now records a unit run (740 passed, 2 skipped) and a `verify-samples` run (12 source and 2 packaged projects). Those project counts match the tree without the NetWasm sample.
- M3: the report now covers the runtime type-name dependency and gives a names-on measurement. The module sizes match the published files on disk.
- M4: `StepOutcome` and the stale Design text are gone, and no references to it remain in this repo's own code.
- M5: `samples/overview.md` now links the experiment, says it is outside CI, and names the license check.

The goal restatement matches the task, so there is no misread to record. The screenshot agrees with the reported values and read counts.

I ran no build, test, audit or hooks, and did not repeat the browser run; those results are the implementer's record. My only edit was a review disposition section in the kitchen's `work.md`, left unstaged for the host.

Follow-ups: the branch was 11 commits behind master when I checked. PR CI still has to confirm `verify-samples` on a clean checkout.
