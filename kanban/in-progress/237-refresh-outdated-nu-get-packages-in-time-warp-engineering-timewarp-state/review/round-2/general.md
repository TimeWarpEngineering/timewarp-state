# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 37dae161caf436c96c94f2cdd3d0adb68045db86..ce248460f8a3d4283fc4ed68455a1a567d79519d
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-state-plus-tests/features/persistence/plus-host-tests.cs:32

Violation, fixed in 09a53aba. The test looked for LoadPersistentStateRequestHandler by ImplementationType, which is null for beta.14 factory registrations. It now checks ServiceType and resolves the handler from a scope, which is stronger than the old assertion. Results states the beta.14 reason and records all 73 Plus tests passing.

### M2 — Severity: bug — Status: fixed

- Location: tests/timewarp-state-tests/architecture/add-timewarp-state-blazor-tests.cs:80

Violation, fixed in 09a53aba for the State, Blazor and Plus assemblies the finding named. Both host tests take concrete types from the generated registrations before host services are added, assert that a known handler is present, and resolve each type with GetRequiredService in a scope. The filter also keeps closed generic pipeline behaviors, because a closed generic reports the assembly of its definition. The Design regions in both tests and in load-persistent-state-request.cs are now correct. The telemetry assembly is still not covered in the Plus host; that is M4.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/237-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-state/work.md:24

Opportunity, fixed in 09a53aba. Results explains the beta.14 factory registration change. How to validate replaces the 'did not apply' line with commands and results: timewarp-state-tests 197 passed, timewarp-state-plus-tests 73 passed, client-integration-tests 76 passed.

### M4 — Severity: bug — Status: open

- Location: tests/timewarp-state-plus-tests/features/persistence/plus-host-tests.cs:21

Violation. The Plus host test still loses coverage that it had before the bump. Trigger (produced): TelemetryBehavior or InitializedStateSnapshotHandler gains a required constructor dependency that a host without AddTimeWarpStateTelemetry does not register. libraryAssemblies lists State, Blazor and Plus only, but this project references timewarp-state-telemetry. The decompiled AddGeneratedMediator in the existing test binary registers 14 closed TelemetryBehavior types and 1 InitializedStateSnapshotHandler. The beta.13 generator emitted AddScoped<T>(services), so ValidateOnBuild checked these types. Beta.14 emits factories, and the new loop filters them out. No test in timewarp-state-telemetry-tests resolves them from a container either. Impact: a telemetry dependency mistake would pass here and fail at the first dispatch in a host. The Results claim that the tests resolve 'every concrete library registration' is also untrue. Nothing fails today, because the extra telemetry dependencies are optional. Fix: add typeof(TimeWarp.State.Telemetry.AssemblyMarker).Assembly to libraryAssemblies and assert that handlerTypes contains typeof(InitializedStateSnapshotHandler). Then rerun timewarp-state-plus-tests and record the result. Recurrence: replacing the list with `type.Assembly != typeof(Should_).Assembly` covers any library the project references later, with no list to maintain.

## Reviewer notes

I reviewed the fix delta since round 1 (commit 09a53aba: two host tests, one Design region and work.md) and rechecked M1, M2 and M3 against it.

Correctness: I decompiled the existing test binaries to read the generated AddGeneratedMediator, and compared how the beta.13 and beta.14 generators emit registrations. Beta.13 registered handlers and behaviors by type; beta.14 uses factories. The new tests capture types before host services are added, so the loop checks only mediator registrations. It covers handlers and closed generic behaviors from the listed assemblies. In timewarp-state-tests the list is complete: State and Blazor are the only libraries in its generated registrations. In timewarp-state-plus-tests the list omits TimeWarp.State.Telemetry, which leaves 15 registrations unchecked (M4).

Weakening check: the changed assertion is not a silent weakening. ServiceType plus resolution is stronger than the old ImplementationType match, and Results gives the reason.

Documentation: the three edited Design regions match the code. No other source or test comment still says ValidateOnBuild catches missing handler dependencies.

Plan alignment: the pins and version are unchanged since round 1 and match the card. The goal restatement still matches the task, so there is no misread to record. The recorded validation now covers the change. The browser end-to-end project was not run locally and is left to CI.

Conclusion: M1, M2 and M3 are fixed. M4 needs a small test edit before this can merge.
