## Goal (implementer restatement)

Fix five cloning edge cases and test the trusted assembly list

- **RR-clone-01:** Constructed: the clone can call a copy constructor with null, and then every clone throws.
- **RR-clone-02:** Constructed: a cycle through an immutable or frozen collection throws.
- **RR-clone-03:** Constructed: state that a reference assembly leaves out is lost without a diagnostic.
- **RR-clone-04:** Constructed: cloning a `ReadOnlyDictionary` drops the key comparer.
- **RR-clone-05:** Constructed: event subscribers are not copied, although the Design region says they are.
- **RR-clone-09:** The trusted assembly list has unused entries and no test guards its claim.

| Case | Fix |
|------|-----|
| A copy constructor is called with null | Leave same-type, single-parameter constructors out of the candidates |
| A cycle through an immutable or frozen collection throws | Look in the map again just before adding |
| A member that a reference assembly omits is lost | Read the implementation assembly |
| A cloned `ReadOnlyDictionary` loses its comparer | Clone the wrapped dictionary and wrap the clone |
| Event subscribers are dropped, but the Design region says they are copied | Keep the behavior and correct the text |

Trust only `TimeWarp.State` and `timewarp-state-plus`, and test every field of both base classes. No org repo was found with the first five triggers.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

- M1. Correct the cloning guide and CloneMap registration order.
- M2. Test the NuGet ref/net11.0 to lib/net11.0 lookup and expect the hidden field to be named.

## Session

2026-12-27 implement-fix-2. Checked the guide against the planner and extended the existing hidden-field fixture.

2026-12-27 implementer, task 215, uncapped. Confirmed all six findings in the claimed source before editing.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T08:42:21Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e60734f1-8820-4376-a814-fccfa7a9be25, max-turns 120, artifacts verdict.json — 2026-12-27T08:45:26Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T08:48:55Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

The planner checks the matching implementation identity in project ref and refint layouts and NuGet ref/<tfm> and lib/<tfm> layouts. A missing implementation for a non-framework, non-record DTO produces TWSG002 with the ProduceReferenceAssembly hint. Framework and record references retain the existing shape checks when no implementation is available.

## Results

Generated clones skip copy constructors, preserve identity through immutable and frozen collection cycles, and wrap the cloned underlying dictionary so its comparer and aliases survive. The planner checks implementation metadata for hidden fields and trusts only the two assemblies whose state bases have field coverage. The Design comment now explains why event subscriptions stay on the original instance.

### How to validate

- Smoke with `NUGET_PACKAGES="$HOME/.nuget/packages" ./bin/dev build`. Passed all 37 projects with zero warnings or errors after fixing naming and comment diagnostics.
- The four files below have no `#if !JARIBU_MULTI` guard. CI runs them as part of Fixie projects. Local checks ran serially from each project's bin/Release/net11.0 directory.
- generated-clone-edge-tests.cs — `FIXIE_TESTS_PATTERN='GeneratedCloneShapeTests.Should_.*' dotnet timewarp-state-tests.dll` passed 28 tests. Expect both constructor paths to succeed, back edges to point to the cloned collections and the case-insensitive view to track cloned storage.
- trusted-clone-fields-tests.cs — `FIXIE_TESTS_PATTERN='TrustedCloneFieldsTests.Should_.*' dotnet TimeWarp.State.Plus.Tests.dll` passed one test. Expect every declared instance field on both bases to be ignored or backed by a visible property.
- state-clone-shape-metadata-tests.cs — `FIXIE_TESTS_PATTERN='StateCloneSourceGenerator_.Should_Check_Metadata_Types.*' dotnet timewarp-state-source-generator-tests.dll` passed 10 tests. Expect only the two trusted names, hidden state diagnosed and DTO hierarchies accepted with matching implementations.
- state-clone-generator-test-driver.cs — helper exercised by the same 10 passing metadata tests, including a reference paired with its implementation.
- `ganda repo audit --fix` passed 45 checks with zero failures and four warnings reported. The output mentions build code style, OIDC scope, unmatched paths and a separate live walk on task 213.

#### Fix pass 2

- Smoke with `NUGET_PACKAGES="$HOME/.nuget/packages" ./bin/dev build`. Passed with zero warnings and errors.
- state-clone-shape-metadata-tests.cs — `FIXIE_TESTS_PATTERN='StateCloneSourceGenerator_.Should_Check_Metadata_Types.*' dotnet timewarp-state-source-generator-tests.dll` from the Release net11.0 output passed all 11 cases. Expect the diagnostic to name private field 'Hidden' for both layouts.
- state-clone-generator-test-driver.cs — exercised by the same fixture with project and NuGet paths. Neither changed file is a standalone Jaribu runfile. CI runs the full suite.
- `ganda repo audit --fix` passed 45 checks with zero failures and four warnings.

### Review

- Round 1, effort 2, roster `general`, commit 8bcdaa60. No bugs. Open: 1 suggestion (M1, `cloning.md` drift) and 1 nit (M2, untested NuGet `ref/<tfm>` lookup). Wontfix: 1 nit (M3, constructed trigger, incremental build).
- Disposition: M1 corrected the guide and CloneMap design notes. M2 added coverage for ref/net11.0 and lib/net11.0. The restatement matches the task, so no misread is recorded.
- Round 2, effort 1, roster `general`, commit 8eb2e81e, fix delta since 8bcdaa60. M1 and M2 verified fixed by reading the delta. No new findings.
- Final counts: 0 open, 2 fixed (1 suggestion, 1 nit), 1 wontfix (nit M3).
- Final disposition: `accepted-exceptions`. M3 stays wontfix because its trigger is constructed: a private field added to a referenced DTO class can go unnoticed on an incremental build, and a clean build reports it.
- Files: `review/review-framework.md`, `review/round-1/` and `review/round-2/`.
