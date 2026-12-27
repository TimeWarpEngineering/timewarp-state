## Session

- Implementation: ganda task work 201 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:34:57Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session b2aed0f2-be2c-49e2-b191-8a5f20f9adf4, max-turns 120, artifacts verdict.json — 2026-12-27T05:36:50Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:40:40Z

## Goal (implementer restatement)

Correct wrong names in core and delete its unused code
- Pass `typeof(TRequest)`, so `ExceptionNotification.RequestName` holds the request.
- Give events 202 and 705 their own names.
- Delete `GetComponentOrder` and the items listed under RR-core-11.
- Delete the static snapshot. Make the parser return its result, and make the logger an extension of `ILogger` that takes the JSON. Update the two test app hosts.
- Record how the converter rounds fractions, accepts undefined enum numbers and turns UTC dates into local time.
- Confirm the usings with a build.
- Correct the Design region of the no-Blazor test: the package allow-list test is the one that catches an unused reference.
- Add table-driven tests that record how catalog arguments are converted. Do not change the conversion.
- `extensions/timewarp-state-options.cs:39`: `UseRouting` has no reader in this repository.
- `extensions/timewarp-state-options.cs:58-89`: the validator's checks cannot fail in normal use. `AddTimeWarpState` fills an empty assembly list first, a null list throws earlier at `.Any()`, and `JsonSerializerOptions` is get-only. Only a null service collection reaches the custom exception.
- `store/store.cs:27,34,51-52`: two fields are assigned and never read.
- `store/store.cs:152-162`: the lost-race branch sits inside the per-type lock. Only a state whose `Initialize` re-enters `GetState` for its own type could reach it.
- `subscriptions.cs:69-75,254-281`: `Equals` and `GetHashCode` on a scoped service, and equality operators on a private struct. Nothing compares either. The Design region says they stay "so they keep compiling".
- `event-ids.cs:30,50,55-57`: five event ids have no use under `source/`.
- `timewarp-state.csproj:28,63,81-83`: a property set to itself, a grant to an assembly that does not exist, and three folders with no files.
- `timewarp-state.csproj:34` and `global-usings.cs:12,21,27,31`: JetBrains.Annotations and three `System` namespaces with no use found by a name search. `global-suppressions.cs` is empty.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

- M1 (RR-core-06) — Derive the name from `RequestType.FullName ?? RequestType.Name`.
- Add a rollback test whose failing request is a nested `SomethingActionSet.Action` and assert that the name includes the action set.
- Update the `ThrowAction` name assertion to the new format.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

Task 198 already removed the two unused Store fields and the lost-race branch. The remaining unused options constructor argument and its test arguments are now gone. The current initialization guard protects publication after state replacement and remains in place.

## Results

Exception notifications now carry the request type and report its full name so subscribers can distinguish nested actions named `Action`. The simple name is the fallback when the full name is unavailable. Events 202 and 705 have distinct names. Each logger call reads its own manifest, and both test hosts use the ILogger extension. Removed unused options, validation, subscription equality code, event IDs and project entries. Added conversion tests without changing the converter and corrected the no-Blazor test's description of package coverage.

### Review disposition

- Disposition: clean after 2 rounds. Roster: general (effort 2 in round 1, effort 1 in round 2).
- Final counts: 1 bug fixed (M1), 0 open, 0 wontfix.
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

### How to validate

- Smoke by running the affected Fixie tests in CI and checking the pipeline report from each test host.
- Expect the nested failure to report a name ending in `FailActionSet+Action`, one entry per distinct behavior in first-seen order, and independent results across manifest reads. Expect fractional rounding, undefined enum numbers and local DateTime values for UTC strings.
- `./bin/dev build` passed with 0 warnings and 0 errors on the M1 fix after making the fixture partial and providing the cancellation token required by the generated action method.
- `./bin/dev --capabilities` reports no files parameter for test. The following Fixie files lack `#if !JARIBU_MULTI` and run in CI.
- `tests/timewarp-state-tests/action-catalog/action-catalog-arguments-tests.cs` compiled, execution deferred to CI.
- `tests/timewarp-state-tests/architecture/no-blazor-dependency-tests.cs` compiled, execution deferred to CI.
- `tests/timewarp-state-tests/extensions/log-timewarp-state-middleware-tests.cs` compiled, execution deferred to CI.
- `tests/timewarp-state-tests/pipeline/pipeline-behavior-registry-tests.cs` compiled, execution deferred to CI.
- `tests/timewarp-state-tests/pipeline/state-transaction-behavior-fixtures.cs` compiled with the nested action set in the M1 build, exercised by CI.
- `tests/timewarp-state-tests/pipeline/state-transaction-behavior-rollback-tests.cs` compiled with both M1 name assertions, execution deferred to CI.
- `tests/timewarp-state-tests/store/store-get-or-add-tests.cs` compiled, execution deferred to CI.
- `tests/timewarp-state-tests/store/store-lifetime-tests.cs` compiled, execution deferred to CI.
- `ganda repo audit --fix` passed 45 checks with 0 failures and 4 warnings. The M1 audit returned the same counts. No auto-fixes were applied.
