# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c778bf177371fdf6e1163635bae99bfe5865c38a..9f40cb1893c5260211b17aa653c8c43401c6752f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tests/timewarp-state-plus-tests/features/persistence/persistence-round-trip-tests.cs:107

Opportunity. The regression test does not build a Plus host, so it does not guard the task's Done-when (a host that references Plus without AddTimeWarpStatePersistence() starts in Development). It registers only LoadPersistentStateRequestHandler, with a fake IStore and logger, and validates that single registration. Trigger (produced): a Plus handler gains a required service that only an opt-in extension registers, which is how RR-plus-01 arose. The generated mediator registers every Plus handler in every host, so samples 02 and 03 would fail at startup again while this test stays green. verify-samples only builds the samples; it does not start them. Impact: the same class of startup failure can return unnoticed. The current code is fine: both built samples started in Development in this review's targeted check. Fix: add a host-level ValidateOnBuild test modelled on ValidateOnBuild_Without_ReduxDevTools in tests/timewarp-state-tests/architecture/add-timewarp-state-blazor-tests.cs:71. Call AddGeneratedMediator<ClientPipeline>(), AddTimeWarpState with the Plus assembly, and AddTimeWarpStateBlazor(), supply test doubles for NavigationManager and IJSRuntime, and do not call AddTimeWarpStatePersistence(). The test project will need the TimeWarp.Mediator.Generators reference and a MediatorScope declaration. Keep the current test for the warning behavior. Recurrence: that host test is the check; the source review of RR-plus-01 in task 186 recommended the same one.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:5

Opportunity. The Design region was not updated for the new decision. It still gives a missing [PersistentState] attribute as the only reason a load is skipped, and does not say why IPersistenceService is optional. Trigger (produced): someone reads the region and makes the parameter required again, because the reason is not recorded: every host's generated mediator registers this handler and Development validates it. The sibling files persistence-service.cs and persistent-state-post-processor.cs both record this reasoning for their optional storage services. Impact: the constraint behind the fix is missing from the place this repo keeps intent. Fix: add one or two lines saying that IPersistenceService is optional because the generated mediator registers this handler in every host that references Plus, and that a [PersistentState] load without it logs a warning and leaves the store unchanged. Recurrence: the host-level test in M1 enforces the constraint; the region explains it.

## Reviewer notes

Reviewed master...HEAD: the handler change, the new test, the global using, and the work.md record, against the task and the restated goal. They match, so there is no misread.

Correctness: the attribute check runs before the null-service check, so states without [PersistentState] never warn. A persistent state without the service warns once and returns before any store write. When persistence is registered, behavior is unchanged. The constructor parameter reorder breaks nothing, because no code constructs the handler directly. I read the constructors of the other Plus handlers and the action-tracking behavior: they need only the store, loggers, the sender, NavigationManager and IJSRuntime, which a WebAssembly host using this library supplies.

Targeted check: the record does not show a real Plus host starting, so I ran the already built samples 02 and 03 with `dotnet run --no-build --no-launch-profile -c Release` and opened each in a browser. The suspected bug was another Plus registration still failing ValidateOnBuild. Both rendered their home page with no Blazor error UI, and the built dotnet.js for each sets applicationEnvironment to Development. The Done-when is met. Sample 02 also logged a 404 for Sample02Wasm.styles.css, which this change does not touch.

Record: build, Plus suite and audit results are present and cover the changed files. No check was silenced or weakened.

Conclusion: the fix is correct. Two items are open: M1, the regression test covers one handler and not a host, and M2, the Design region omits the new optional dependency.
