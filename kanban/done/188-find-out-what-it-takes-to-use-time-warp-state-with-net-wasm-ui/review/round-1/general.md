# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: de56b6b8b4affcefd5d16eafe5e49aa05bf77f4d..4ec1349da51f94e5512c48dad042441e00a30943
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tools/dev-cli/endpoints/verify-samples-command.cs:66

Violation. The NetWasm sample is pulled into the normal CI pipeline and will fail it. Trigger (produced): `dev verify-samples`, which `dev workflow` and `dev ci` run on this PR because samples/** and tools/** are build paths. It globs every *.csproj under samples/, skipping only bin and obj, so samples/netwasm/probe.csproj becomes a source sample and gets `dotnet build -c Release`. On a clean checkout bin/mediator does not exist, because only run.sh clones it, so the Mediator contracts are missing and the compile fails. If the build did pass, scripts/sample-smoke.cs receives the same project list and its default switch arm throws `No startup check for ...` for Sdk="NetWasm.Sdk". Impact: CI and the local CI step fail, the restricted-license NetWasm toolchain runs in CI, and the task constraint `Keep the sample out of the shipped packages and out of the normal build` is broken. Being outside timewarp-state.slnx does not help. Fix: exclude samples/netwasm from the project discovery in verify-samples, so it reaches neither the build loop nor the smoke arguments, and state the reason in that file's Design region. Recurrence: put the exclusion in a small pure helper beside SampleInputs and cover it in tests/timewarp-state-tests/packaging/sample-inputs-tests.cs. Found by reading the code; no command was run.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/188-find-out-what-it-takes-to-use-time-warp-state-with-net-wasm-ui/work.md:39

Opportunity. The recorded validation does not cover the change. Trigger (produced): the diff edits tests/timewarp-state-tests/timewarp-state-tests.csproj, moves Nuru and Nuru.DevCli to beta.35 and Amuru to beta.22, and rewrites the check-version and run-lookup steps of the release pipeline. `### How to validate` records a build, self-install, an invalid-package check, the sample publishes and an audit. It records no unit-test run (`CI runs this Fixie suite`) and no verify-samples run. Impact: the linked DevCli sources in the tests project are only known to compile, and the missing verify-samples run hid M1. Fix: after fixing M1, run the unit tests and verify-samples (or `dev ci`) and record the commands and results in work.md. Recurrence: the localCi step in dev.jsonc already runs these stages before the push.

### M3 — Severity: suggestion — Status: open

- Location: kanban/in-progress/188-find-out-what-it-takes-to-use-time-warp-state-with-net-wasm-ui/report/analysis.md:51

Opportunity. The report omits a runtime dependency that affects both the port and the size figure. Trigger (produced): samples/netwasm/probe.csproj:6 sets NetWasmTypeNames=false for the measured builds. With that setting NetWasm reads type names as `type#<id>`; that text is in the published diagnostics module, and the NetWasm.UI docs say to disable names only when the app does not read them at run time. TimeWarp code does read them: the persistence storage key is Type.FullName (source/timewarp-state-plus/features/persistence/persistent-state-storage-key.cs:16), ExceptionNotification.RequestName uses it, and state-manifest.cs says Type.Name is the timewarp.state.state_type span value that must match the manifest. Impact: with names off, storage keys would no longer be the type name and telemetry or DevTools names would not match the manifest. An app that needs those features must turn names on, so the 270,619-byte increase is a lower bound for it. The runtime table and the persistence, telemetry and DevTools rows do not mention this. Fix: add a runtime-evidence row for type names, note the dependency in those three feature rows, and say in the download section that the figure excludes type names. Measure a names-on build if cheap. Recurrence: have the port use generated constant names instead of Type.FullName and name that in follow-up card 3 or 6.

### M4 — Severity: nit — Status: open

- Location: tools/dev-cli/endpoints/workflow/pipeline-console.cs:10

Opportunity. The release-pipeline change leaves stale intent and dead distinctions behind. Trigger (produced): ReleasePipeline no longer calls RunStepAsync, and the only remaining caller, pr-pipeline.cs:53, compares the result with StepOutcome.Succeeded only. The Design region still says the release pipeline names a different abort reason for each outcome, and still lists check-version among the steps that report through Environment.ExitCode here. Impact: a Design region is intent evidence, and this one now describes behavior that is gone. Fix: return bool from RunStepAsync, delete StepOutcome, and drop those Design sentences. The smaller option is to correct the Design region only. Recurrence: none needed beyond the deletion.

### M5 — Severity: nit — Status: open

- Location: samples/overview.md:3

Opportunity. The samples index does not mention the new sample. Trigger (produced): a reader opens samples/overview.md, which lists the samples and says all of them except sample 00 auto ProjectReference the source projects and are checked by verify-samples. samples/netwasm compiles linked sources, has its own run script and must stay out of verify-samples. Impact: the documented command is hard to find and the overview is inaccurate. Fix: add a short NetWasm entry linking samples/netwasm/readme.md that says it is an isolated experiment outside the solution and CI, and names the toolchain license check. Recurrence: none needed.

## Reviewer notes

I reviewed the full diff against master: the NetWasm sample, the report, the central package pins, the tests project, and the dev-cli release changes. I also read the DevCli beta.35 sources those changes call and the verify-samples and smoke scripts that discover sample projects.

Goal: the implementer restatement repeats the task's checklist, constraints and done-when line without changing them, so there is no misread to record.

Sample: the state, sync and async actions, two component types and two binding strategies match the checklist. The rollback check uses reference identity, and the clone check compares the GUID and the previous state. The versions are pinned: NwUi.Browser 0.23.0, NetWasm.Sdk 0.17.1, and Mediator by commit. The screenshot shows Rollback verified, values 1/1, state-signal reads 3/3 and property-signal reads 2/2, which matches the report table. Its title, labels and copy fit the page.

Report: the source paths I checked exist. The Wasm sizes match the published files, and both response totals reproduce from those files. The recommendation, follow-up cards, sizes and license terms are present. The gap is the type-name dependency in M3.

Release pipeline: the new check runs with the asserted version, proceeds only for a new or partially published version, and keeps a specific abort reason. Cancellation and exceptions are still caught with the current step name. The shared run lookup keeps the workflow, commit and success filters. I found no behavior defect there, only the leftovers in M4.

Normal build: the sample is outside the solution, but verify-samples discovers projects by folder, so it enters CI and fails (M1). The recorded results contain no test or verify-samples run (M2).

The .editorconfig, banned-symbol and TimeWarp version changes look like audit baseline updates, so I did not flag them. I ran no build, test, audit or hook.
