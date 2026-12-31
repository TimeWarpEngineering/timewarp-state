# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: dd75f814d5fa72813d44a1887d4d916cfde6e0c6..37dae161caf436c96c94f2cdd3d0adb68045db86
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/timewarp-state-plus-tests/features/persistence/plus-host-tests.cs:34

Violation. The bump breaks an existing test. Trigger (produced): run timewarp-state-plus-tests with Mediator 15.0.0-beta.14. AddGeneratedMediator now registers supported handlers through constructor factories, so ServiceDescriptor.ImplementationType is null. The assertion `serviceDescriptor.ImplementationType == typeof(LoadPersistentStateRequestHandler)` finds no match. The beta.14 release notes describe this change and say to check ServiceType and ImplementationFactory instead. Confirmed with one targeted command, run without a build because this assertion was suspect: `dotnet vstest tests/timewarp-state-plus-tests/bin/Release/net11.0/TimeWarp.State.Plus.Tests.dll --TestCaseFilter:'FullyQualifiedName~ValidateOnBuild_Without_Persistence'`. PlusHostTests.Should_.ValidateOnBuild_Without_Persistence failed at line 34. The adapter ignored the filter and ran the project: 1 failed, 72 passed. Impact: CI fails and the release wave stops. Fix: assert on ServiceType == typeof(LoadPersistentStateRequestHandler), or resolve that handler from the scope, which also covers part of M2. State the beta.14 reason in Results so the changed assertion is not a silent weakening. Recurrence: this test already catches it; run the test projects that call AddGeneratedMediator on every Mediator bump.

### M2 — Severity: bug — Status: open

- Location: tests/timewarp-state-tests/architecture/add-timewarp-state-blazor-tests.cs:70

Violation. The bump silently weakens two host validation tests. Trigger (produced): a handler linked by AddGeneratedMediator gains a constructor dependency that the host does not register. The beta.14 release notes say ValidateOnBuild cannot detect missing dependencies inside factories; they fail at first resolution. ValidateOnBuild_Without_ReduxDevTools here and ValidateOnBuild_Without_Persistence in tests/timewarp-state-plus-tests/features/persistence/plus-host-tests.cs:16 only build the provider and resolve IStore, so they would still pass. I read this from the release notes and the test code; I did not run a missing-dependency case. Impact: a host can ship with a handler that fails at its first dispatch, which is what these tests exist to prevent. The Design text at line 11, 'A handler whose services are missing fails ValidateOnBuild', is now false. The Design text in source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:9-10 says Development validation is why IPersistenceService must be optional, and that reason is outdated too. Fix: in both tests, create a scope and resolve every concrete handler the generated mediator registered from the referenced State, Blazor and Plus assemblies with GetRequiredService. Take the types from the service collection's ServiceType values so new handlers are covered automatically, and assert the set is not empty. If a handler cannot resolve in the test host, register the service it needs or record why it is excluded. Correct both Design regions. Recurrence: the resolve-all loop fails when a handler's dependency is missing.

### M3 — Severity: suggestion — Status: open

- Location: kanban/in-progress/237-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-state/work.md:24

Opportunity. The validation record does not cover the change. It says targeted tests did not apply because only package and version properties changed. Trigger (produced): this bump changes generated registration code at runtime, which a clean build cannot show, and a test fails (M1). Impact: the record reads as validated while the branch is red. Fix: after M1 and M2, run the test projects that call AddGeneratedMediator, at least timewarp-state-tests and timewarp-state-plus-tests. Record the commands and results in How to validate, and replace the 'did not apply' line. Name the beta.14 factory registration change in Results. Recurrence: read the package's release notes during a bump and run the affected test projects.

## Reviewer notes

I reviewed the full diff (two Mediator pins and the State version), the card, the goal restatement and the recorded Results. I also read the Mediator beta.14 release notes, its generator build props compared with beta.13, and the code in this repo that depends on the behaviour that changed.

Pins and version: both packages are on NuGet.org at beta.14, and the restore assets in the worktree resolve them. No other project file pins Mediator. The sample guides still pin Mediator beta.13 next to the published State beta.26, which is a matching pair, so I raised nothing there. Version is beta.28 as the card requires.

Behaviour: beta.14 registers generated types and supported handlers through constructor factories. I searched for uses of ImplementationType, ImplementationFactory, ValidateOnBuild, GeneratedMediatorAttribute and the removed manifest members. The search found one assertion that now fails (M1) and two host tests whose validation no longer covers handler dependencies (M2). The code uses MediatorManifest.Json only, which still exists. The test app's Services page will show a blank implementation type for generated handlers; that is cosmetic, and the browser test for that page checks only IStore.

Diagnostics: the recorded build has 0 warnings and 0 errors, so the new TWM014 to TWM016 errors do not fire in the projects that build covers.

Plan alignment: the restatement matches the task, with no misread. The recorded validation is thin because it treats the bump as having no runtime effect (M3).

Conclusion: the version edits are correct, but the branch needs a fix pass before it can merge.
