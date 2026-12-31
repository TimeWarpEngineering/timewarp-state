# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: dd75f814d5fa72813d44a1887d4d916cfde6e0c6..37dae161caf436c96c94f2cdd3d0adb68045db86
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-state-plus-tests/features/persistence/plus-host-tests.cs:34

Violation. The bump breaks an existing test. Trigger (produced): run timewarp-state-plus-tests with Mediator 15.0.0-beta.14. AddGeneratedMediator now registers supported handlers through constructor factories, so ServiceDescriptor.ImplementationType is null. The assertion `serviceDescriptor.ImplementationType == typeof(LoadPersistentStateRequestHandler)` finds no match. The beta.14 release notes describe this change and say to check ServiceType and ImplementationFactory instead. Confirmed with one targeted command, run without a build because this assertion was suspect: `dotnet vstest tests/timewarp-state-plus-tests/bin/Release/net11.0/TimeWarp.State.Plus.Tests.dll --TestCaseFilter:'FullyQualifiedName~ValidateOnBuild_Without_Persistence'`. PlusHostTests.Should_.ValidateOnBuild_Without_Persistence failed at line 34. The adapter ignored the filter and ran the project: 1 failed, 72 passed. Impact: CI fails and the release wave stops. Fix: assert on ServiceType == typeof(LoadPersistentStateRequestHandler), or resolve that handler from the scope, which also covers part of M2. State the beta.14 reason in Results so the changed assertion is not a silent weakening. Recurrence: this test already catches it; run the test projects that call AddGeneratedMediator on every Mediator bump.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-state-tests/architecture/add-timewarp-state-blazor-tests.cs:70

Violation. The bump silently weakens two host validation tests. Trigger (produced): a handler linked by AddGeneratedMediator gains a constructor dependency that the host does not register. The beta.14 release notes say ValidateOnBuild cannot detect missing dependencies inside factories; they fail at first resolution. ValidateOnBuild_Without_ReduxDevTools here and ValidateOnBuild_Without_Persistence in tests/timewarp-state-plus-tests/features/persistence/plus-host-tests.cs:16 only build the provider and resolve IStore, so they would still pass. I read this from the release notes and the test code; I did not run a missing-dependency case. Impact: a host can ship with a handler that fails at its first dispatch, which is what these tests exist to prevent. The Design text at line 11, 'A handler whose services are missing fails ValidateOnBuild', is now false. The Design text in source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:9-10 says Development validation is why IPersistenceService must be optional, and that reason is outdated too. Fix: in both tests, create a scope and resolve every concrete handler the generated mediator registered from the referenced State, Blazor and Plus assemblies with GetRequiredService. Take the types from the service collection's ServiceType values so new handlers are covered automatically, and assert the set is not empty. If a handler cannot resolve in the test host, register the service it needs or record why it is excluded. Correct both Design regions. Recurrence: the resolve-all loop fails when a handler's dependency is missing.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/237-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-state/work.md:24

Opportunity. The validation record does not cover the change. It says targeted tests did not apply because only package and version properties changed. Trigger (produced): this bump changes generated registration code at runtime, which a clean build cannot show, and a test fails (M1). Impact: the record reads as validated while the branch is red. Fix: after M1 and M2, run the test projects that call AddGeneratedMediator, at least timewarp-state-tests and timewarp-state-plus-tests. Record the commands and results in How to validate, and replace the 'did not apply' line. Name the beta.14 factory registration change in Results. Recurrence: read the package's release notes during a bump and run the affected test projects.

## Reviewer summary

Round 1 review of task 237 at 37dae161: a fix pass is needed. Two bugs and one suggestion are open.

The version edits are right. TimeWarp.Mediator and TimeWarp.Mediator.Generators move to 15.0.0-beta.14, both are on NuGet.org, and the worktree's restore assets resolve them. Version is 12.0.0-beta.28 as the card asks. The goal restatement matches the task, so there is no misread to record.

The problem is a behaviour change in Mediator beta.14 that the bump did not account for. AddGeneratedMediator now registers generated types and supported handlers through constructor factories.

M1 (bug): PlusHostTests.Should_.ValidateOnBuild_Without_Persistence now fails, because it looks for a handler by ImplementationType, which is null for factory registrations. CI will be red.
M2 (bug): ValidateOnBuild can no longer see missing handler dependencies, so two host validation tests lose the coverage they were written for.
M3 (suggestion): the recorded validation says tests did not apply, which is why M1 was missed.

I ran no build, full test run or audit. I ran one targeted command to check M1, against the implementer's existing binaries with no build: `dotnet vstest tests/timewarp-state-plus-tests/bin/Release/net11.0/TimeWarp.State.Plus.Tests.dll --TestCaseFilter:'FullyQualifiedName~ValidateOnBuild_Without_Persistence'`. The Fixie adapter ignored the filter and ran that whole project: 1 failed, 72 passed. I did not run the other test projects, so the fix pass should check them too.

The fix needs edits to test files. The card's 'Edit Directory.Packages.props in this repo only' reads as a limit on where to pin versions, not a ban on repairing what the bump breaks.

Also worth knowing: 12.0.0-beta.27 was never tagged or published (the latest release is beta.26), so this release skips a number. The card asks for that explicitly, so it is not a finding.

I added the review record to Results in work.md and left it unstaged for the host. No product files were changed.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
