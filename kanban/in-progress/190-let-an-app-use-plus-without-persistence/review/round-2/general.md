# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 9f40cb1893c5260211b17aa653c8c43401c6752f..eb0ec70701d7ab912071eadd8d89d94516de8933
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-state-plus-tests/features/persistence/plus-host-tests.cs:16

Opportunity. The round 1 regression test registered only LoadPersistentStateRequestHandler, so it did not guard the Done-when for a whole Plus host. Fixed in 609a0dc6: ValidateOnBuild_Without_Persistence builds a host with AddGeneratedMediator<ClientPipeline>(), AddTimeWarpState scanning the Plus assembly, and AddTimeWarpStateBlazor(), with ValidateOnBuild and ValidateScopes on and no AddTimeWarpStatePersistence(). It asserts that IPersistenceService is absent and that the generated load handler is registered. The test project now references TimeWarp.Mediator.Generators and declares the ClientPipeline MediatorScope. The earlier warning test is kept.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:8

Opportunity. The Design region did not record why IPersistenceService is optional. Fixed in 609a0dc6: the region now says the generated mediator registers this handler in every Plus host, so Development validation requires the service to be optional, and that a [PersistentState] load without it warns and leaves the store unchanged. This matches the code.

## Reviewer notes

Reviewed the delta since round 1: fix commit 609a0dc6 and the later kitchen commit eb0ec707, which only adds a line to work.md.

Host test: it follows the existing ValidateOnBuild_Without_ReduxDevTools test in timewarp-state-tests. The generated mediator supplies the Plus handlers, and the assertion on LoadPersistentStateRequestHandler prevents a pass when the generator links nothing. If a Plus handler gains a required service that only an opt-in extension registers, container validation should fail this test. I concluded that from the code and did not run a mutation. AddOptions is a fair stand-in for a real host, because TimerState takes IOptions<MultiTimerOptions>, which is a framework service and not a Plus opt-in. AddTimeWarpState supplies the null logger.

Fixture change: the two SaveHandler classes are empty handlers for fixture actions that had none. They take no dependencies and loosen no assertion. No check was silenced or weakened.

Design region: the new text agrees with the handler's behavior.

Record: Results and How to validate cover every changed test file and the build, suite and audit outcomes. scripts/test.cs builds and runs the Plus test project, which supports the statement that CI runs it. The restated goal still matches the task.

Conclusion: M1 and M2 are fixed, with no new findings. No targeted command was needed.
