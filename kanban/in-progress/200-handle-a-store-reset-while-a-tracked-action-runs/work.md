## Session

- Implementation: Codex, task 200 (2026-12-27).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T01:21:16Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 911942d1-0bdd-4591-8b1f-39a56c634eae, max-turns 80, artifacts verdict.json — 2026-12-27T01:23:52Z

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

## Notes

Confirmed that the behavior sends only the action from its finally block and that the completion handler removes it before using a seedless Aggregate on the remaining list.

## Results

Action tracking now carries the store lifetime token from start to completion. A completion from an earlier lifetime leaves the new list untouched, even if the same action instance has started again. Genuine mismatches still throw the intended exception because `string.Join` can format an empty list.

### How to validate

- Smoke — Run the action tracking integration tests in CI. They reset the store inside the tracked handler, with and without restarting the same action, and send unmatched completions against empty and populated lists.
- Expect — The old completion leaves the fresh list empty or preserves the restarted action. Both mismatches report "Action was not found in the active action list."
- `./bin/dev build` passed with zero warnings and errors after correcting analyzer naming and comment placement.
- `tests/client-integration-tests/pipeline/action-tracking-tests.cs` compiled. This Fixie file has no `#if !JARIBU_MULTI` guard and is not a standalone runfile. CI runs it.
- `ganda repo audit --fix` passed with 46 checks passed, zero failed and three warnings (build-code-style, pull-request-id-token, written-paths).

### Review

- Round 1, effort 1, roster general: 2 open bugs (M1, M2), both in the new tests. No finding against the product code. Not yet disposed; a fix pass is needed.
- M1: `ReportMissingAction_WhenTrackingIsEmptyOrContainsAnotherAction` fails when run.
- M2: `IgnoreCompletion_WhenResetLeavesTrackingEmpty` cannot fail on the old handler.
- Files: `review/review-framework.md`, `review/round-1/`.
