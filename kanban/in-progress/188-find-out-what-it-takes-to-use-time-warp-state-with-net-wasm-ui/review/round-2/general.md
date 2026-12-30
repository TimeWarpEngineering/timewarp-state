# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 4ec1349da51f94e5512c48dad042441e00a30943..3717a2e2cd7b63d32999ec6561be9f3b75d108aa
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/verify-samples-command.cs:69

Violation. The NetWasm sample was pulled into verify-samples, and so into the normal CI pipeline. Fixed: project discovery now filters relative paths through SampleInputs.ShouldVerify, which excludes the netwasm/ folder and bin/obj segments before both the build loop and the smoke-test arguments. The Design region states the reason. Recurrence: ExcludeOnlyTheExperimentAndBuildOutputs in sample-inputs-tests.cs covers the exclusion, and also checks that netwasm-other and the mandatory samples stay included.

### M2 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/188-find-out-what-it-takes-to-use-time-warp-state-with-net-wasm-ui/work.md:40

Opportunity. The recorded validation did not cover the change. Fixed: work.md now records scripts/test.cs (nine suites, 740 passed, two skipped) and ./bin/dev verify-samples (12 source and two packaged projects, trimmed publish and Chromium smoke checks). The project counts match the csproj files under samples/ once netwasm is excluded.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/188-find-out-what-it-takes-to-use-time-warp-state-with-net-wasm-ui/report/analysis.md:42

Opportunity. The report omitted the runtime type-name dependency. Fixed: it now has a runtime-evidence row for type names, notes in the persistence, telemetry and DevTools manifest rows, a lower-bound statement on the download figure, a names-on measurement, and generated name constants in follow-up card 3. The names-on module sizes (133,913 and 414,173 bytes) match the published files on disk, and the reported differences are correct.

### M4 — Severity: nit — Status: fixed

- Location: tools/dev-cli/endpoints/workflow/pipeline-console.cs:52

Opportunity. The release-pipeline change left stale Design text and unused outcome values. Fixed: RunStepAsync returns bool, StepOutcome is deleted with no remaining references in this repo's own code, and the Design region no longer mentions check-version or release-specific outcomes. The separate cancelled, threw and failed messages are kept.

### M5 — Severity: nit — Status: fixed

- Location: samples/overview.md:71

Opportunity. The samples index did not mention the new sample. Fixed: overview.md links samples/netwasm/readme.md, says the experiment stays outside the solution and CI including verify-samples, and names the toolchain license check. The ProjectReference sentence now covers only the other numbered samples.

## Reviewer notes

I reviewed the fix delta 4ec1349d..3717a2e2: the sample discovery filter and its test, the verify-samples command, the pipeline step runner and its one remaining caller, the samples index, the report edits and the recorded results. I also read scripts/sample-smoke.cs to confirm that the filtered project list is what it receives. A search for other places that collect sample projects found none that would pick up the NetWasm one.

All five earlier findings are resolved. The path filter handles both separators, matches only the top-level netwasm folder, and keeps the earlier bin and obj exclusion. The boolean step result loses no information that a caller used. The new report figures agree with the module files on disk, and its claims about Type.FullName storage and cache keys match the State.Plus source.

The goal restatement matches the task, so there is no misread. In the screenshot, the title, panel headings, values and read counts agree with the documented result: 1/1, whole-state reads 3/3, property reads 2/2, and Rollback verified. I have no new findings. I ran no gates or targeted checks.
