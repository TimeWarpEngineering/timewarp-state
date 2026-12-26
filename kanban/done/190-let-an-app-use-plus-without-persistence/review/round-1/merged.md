# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c778bf177371fdf6e1163635bae99bfe5865c38a..9f40cb1893c5260211b17aa653c8c43401c6752f
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-state-plus-tests/features/persistence/persistence-round-trip-tests.cs:107

Opportunity. The regression test does not build a Plus host, so it does not guard the task's Done-when (a host that references Plus without AddTimeWarpStatePersistence() starts in Development). It registers only LoadPersistentStateRequestHandler, with a fake IStore and logger, and validates that single registration. Trigger (produced): a Plus handler gains a required service that only an opt-in extension registers, which is how RR-plus-01 arose. The generated mediator registers every Plus handler in every host, so samples 02 and 03 would fail at startup again while this test stays green. verify-samples only builds the samples; it does not start them. Impact: the same class of startup failure can return unnoticed. The current code is fine: both built samples started in Development in this review's targeted check. Fix: add a host-level ValidateOnBuild test modelled on ValidateOnBuild_Without_ReduxDevTools in tests/timewarp-state-tests/architecture/add-timewarp-state-blazor-tests.cs:71. Call AddGeneratedMediator<ClientPipeline>(), AddTimeWarpState with the Plus assembly, and AddTimeWarpStateBlazor(), supply test doubles for NavigationManager and IJSRuntime, and do not call AddTimeWarpStatePersistence(). The test project will need the TimeWarp.Mediator.Generators reference and a MediatorScope declaration. Keep the current test for the warning behavior. Recurrence: that host test is the check; the source review of RR-plus-01 in task 186 recommended the same one.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:5

Opportunity. The Design region was not updated for the new decision. It still gives a missing [PersistentState] attribute as the only reason a load is skipped, and does not say why IPersistenceService is optional. Trigger (produced): someone reads the region and makes the parameter required again, because the reason is not recorded: every host's generated mediator registers this handler and Development validates it. The sibling files persistence-service.cs and persistent-state-post-processor.cs both record this reasoning for their optional storage services. Impact: the constraint behind the fix is missing from the place this repo keeps intent. Fix: add one or two lines saying that IPersistenceService is optional because the generated mediator registers this handler in every host that references Plus, and that a [PersistentState] load without it logs a warning and leaves the store unchanged. Recurrence: the host-level test in M1 enforces the constraint; the region explains it.

## Reviewer summary

The fix works, but I left two small findings open for a fix pass: one on test coverage and one on a stale Design region.

`IPersistenceService` is now optional in `LoadPersistentStateRequestHandler`. A `[PersistentState]` load without persistence logs a warning and leaves the store unchanged; other states still skip quietly. The restated goal matches the task, so there is no misread to record. Moving the constructor parameter breaks no caller, because only dependency injection constructs the handler.

The recorded results cover the build, the Plus test suite (57 passed, one skipped) and the audit. They do not show that a real Plus host starts, which is what the task asks for. I ran one targeted check for that: `dotnet run --no-build --no-launch-profile -c Release` on the already built samples 02 and 03, each opened in a browser. The suspected bug was another Plus registration still failing startup validation. Both samples rendered their home page with no Blazor error, and their built boot files set the client environment to Development. Sample 02 logged one 404, for `Sample02Wasm.styles.css`, which is unrelated to this change. I did not run a build, test suite, audit or hook, and both sample servers are stopped.

Open findings:
- M1 (suggestion): the new test registers only this one handler, so it would miss the same startup failure in any other Plus handler.
- M2 (nit): the handler's Design region does not mention the new optional dependency.

## Reviewer detail

fix pass needed for open findings M1, M2
