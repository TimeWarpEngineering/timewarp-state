# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 37dae161caf436c96c94f2cdd3d0adb68045db86..ce248460f8a3d4283fc4ed68455a1a567d79519d
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-state-plus-tests/features/persistence/plus-host-tests.cs:32

Violation, fixed in 09a53aba. The test looked for LoadPersistentStateRequestHandler by ImplementationType, which is null for beta.14 factory registrations. It now checks ServiceType and resolves the handler from a scope, which is stronger than the old assertion. Results states the beta.14 reason and records all 73 Plus tests passing.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-state-tests/architecture/add-timewarp-state-blazor-tests.cs:80

Violation, fixed in 09a53aba for the State, Blazor and Plus assemblies the finding named. Both host tests take concrete types from the generated registrations before host services are added, assert that a known handler is present, and resolve each type with GetRequiredService in a scope. The filter also keeps closed generic pipeline behaviors, because a closed generic reports the assembly of its definition. The Design regions in both tests and in load-persistent-state-request.cs are now correct. The telemetry assembly is still not covered in the Plus host; that is M4.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/237-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-state/work.md:24

Opportunity, fixed in 09a53aba. Results explains the beta.14 factory registration change. How to validate replaces the 'did not apply' line with commands and results: timewarp-state-tests 197 passed, timewarp-state-plus-tests 73 passed, client-integration-tests 76 passed.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-state-plus-tests/features/persistence/plus-host-tests.cs:21

Violation. The Plus host test still loses coverage that it had before the bump. Trigger (produced): TelemetryBehavior or InitializedStateSnapshotHandler gains a required constructor dependency that a host without AddTimeWarpStateTelemetry does not register. libraryAssemblies lists State, Blazor and Plus only, but this project references timewarp-state-telemetry. The decompiled AddGeneratedMediator in the existing test binary registers 14 closed TelemetryBehavior types and 1 InitializedStateSnapshotHandler. The beta.13 generator emitted AddScoped<T>(services), so ValidateOnBuild checked these types. Beta.14 emits factories, and the new loop filters them out. No test in timewarp-state-telemetry-tests resolves them from a container either. Impact: a telemetry dependency mistake would pass here and fail at the first dispatch in a host. The Results claim that the tests resolve 'every concrete library registration' is also untrue. Nothing fails today, because the extra telemetry dependencies are optional. Fix: add typeof(TimeWarp.State.Telemetry.AssemblyMarker).Assembly to libraryAssemblies and assert that handlerTypes contains typeof(InitializedStateSnapshotHandler). Then rerun timewarp-state-plus-tests and record the result. Recurrence: replacing the list with `type.Assembly != typeof(Should_).Assembly` covers any library the project references later, with no list to maintain.

## Reviewer summary

Round 2 review of task 237 at ce248460: M1, M2 and M3 are fixed. One new bug, M4, is open, so one more small fix pass is needed.

The fix pass repaired both host tests. They now find the known handler by ServiceType, and they resolve the State, Blazor and Plus registrations in a scope. The Design notes are correct, and the recorded test runs cover the change: 197, 73 and 76 passed.

M4 (bug): the Plus host test lists only the State, Blazor and Plus assemblies. That host also registers 15 telemetry services from TimeWarp.State.Telemetry (14 TelemetryBehavior and 1 InitializedStateSnapshotHandler). Mediator beta.13 registered them by type, so ValidateOnBuild checked their dependencies. In beta.14 they are factories, and the new loop skips them. Nothing is broken today, because their extra dependencies are optional, but the bump still removes that check. My round 1 fix text for M2 named only the three assemblies, so the implementer did what it asked. The fix is to include the telemetry assembly, or to select everything outside the test assembly.

I ran no build, tests, audit or hooks. I decompiled the existing test binaries and both generator versions to compare registrations. I added the round 2 record to Results in work.md and left it unstaged for the host. No product files were changed.

## Reviewer detail

fix pass needed for open findings M4
