## Session

- Implementation: Codex, task 200 (2026-12-27).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T01:21:16Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 911942d1-0bdd-4591-8b1f-39a56c634eae, max-turns 80, artifacts verdict.json — 2026-12-27T01:23:52Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T01:26:42Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T01:57:11Z

## Goal (implementer restatement)

- Handle a store reset while a tracked action runs.
- RR-plus-05: When the store is reset while a tracked action runs, completing that action throws, and the error text is misleading.
- A completion that started before the reset is ignored.
- A real mismatch still reports the intended message, built with `string.Join`.
- Returning early for every empty list would hide real mismatches.
- Test an empty list and one that a new action has filled again.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

Fix pass 3 investigated the local CI failure. The original coverage showed all reset test lines ran. The persistence test reached the second tab's Purple GUID assertion (persistence-test-page-tests.cs, line 94) and never reached line 95. The CI excerpt omitted the assertion output, so the cause remains unconfirmed. The exporter test SwallowADownInspector deliberately logs the exception in the excerpt and passed with that same log on rerun.

Fix pass 2 addresses M1 and M2 by checking the exception notifications the client pipeline publishes for unmatched completions and verifying that stale completions publish none.

Confirmed that the behavior sends only the action from its finally block and that the completion handler removes it before using a seedless Aggregate on the remaining list.

## Results

Action tracking now carries the store lifetime token from start to completion. A completion from an earlier lifetime leaves the new list untouched, even if the same action instance has started again. Genuine mismatches still throw the intended exception because `string.Join` can format an empty list.

No product change: The local CI failure did not recur in the browser suite on the same code. The evidence does not identify a defect in action tracking.

### How to validate

- Smoke — Run both targeted Fixie commands below from `tests/` and the browser suite from the repository root. The action tracking tests reset the store inside the tracked handler, with and without restarting the same action, and send unmatched completions against empty and populated lists.
- Expect — The old completion publishes no exception and leaves the fresh list empty or preserves the restarted action. Both mismatches report "Action was not found in the active action list."
- `./bin/dev build` passed with zero warnings and errors on fix pass 3.
- `tests/client-integration-tests/pipeline/action-tracking-tests.cs` has no `#if !JARIBU_MULTI` guard and is not a standalone runfile. `dotnet fixie client-integration-tests --configuration Release --no-build --tests '*ActionTracking_Should*'` passed all seven tests.
- `tests/timewarp-state-devtools-tests/wasm-exporter-tests.cs` has no standalone runfile guard. `dotnet fixie timewarp-state-devtools-tests --configuration Release --no-build --tests '*DevToolsWasmExporter_Should*'` passed all 17 tests.
- `./bin/dev e2e --skip-setup` passed all 12 tests with zero skipped, including TestPersistence and TestResetStore.
- `ganda repo audit --fix` passed with 45 checks passed, zero failures and four warnings.

### Review

- Round 1, effort 1, roster general: 2 open bugs (M1, M2), both in the new tests. No finding against the product code. Fix pass 2 addressed both findings in the tests.
- M1: `ReportMissingAction_WhenTrackingIsEmptyOrContainsAnotherAction` now clears ApplicationState before each send and checks each published message.
- M2: `IgnoreCompletion_WhenResetLeavesTrackingEmpty` and the refilled-list case now check for a null exception message immediately after the old completion.
- Round 2, effort 1, roster general: M1 and M2 fixed, no new findings. Final counts: 2 bugs fixed, 0 open, 0 wontfix.
- Disposition: clean.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.
