## Session

- Implementation: 01a2b673-fa79-7f71-b317-f6d7395d28f6 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:47:27Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 493667eb-9505-4b03-87d4-821641f6424c, max-turns 80, artifacts verdict.json — 2026-12-27T07:50:24Z

## Goal (implementer restatement)

Decide how telemetry records a cancelled action, and correct its documentation
- **RR-channel-14:** Do not report a cancelled action as an error (evidence gap).
- **RR-channel-16:** Correct documentation and comments that no longer match the code (documentation drift).
- Write the rule in the telemetry Design region. Proposed: a cancelled request gets a tag and no error, and an unrelated timeout stays an error. `IsCancellationRequested` alone cannot tell them apart.
- Correct the readme and comments: exception data is still sent when snapshots are off, a skipped snapshot is logged at Debug level, there are two ingest routes, and there is a browser exporter.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2

## Notes

Tasks 189 and 205 are done. Snapshot logging now lives in StateSnapshotRecorder. Its missing resolver and missing type information paths both use LogDebug. The old warning comment was already gone. The server and browser exporter readmes confirm the two routes and the browser ActivityListener.

## Results

Telemetry now tags a cancelled request with `timewarp.state.cancelled=true` and leaves the span status unset without recording an exception. The exception must carry the cancelled request token. An independent timeout still records an error even when both tokens are cancelled. The telemetry documentation explains exception data with snapshots disabled, Debug logging for missing JSON metadata, both inspector routes and the browser exporter.

### How to validate

- Smoke — Dispatch actions that throw OperationCanceledException with the cancelled request token, an independently cancelled timeout token, and no token.
- Expect — All three rethrow the original exception. Only request cancellation has the tag and an empty event list. The timeout and tokenless cases have Error status and an exception event.
- `./bin/dev build` passed with zero warnings and zero errors after fixing TWA0023 and moving the tests into a separate file for TWA0038.
- `tests/timewarp-state-telemetry-tests/telemetry-cancellation-tests.cs` compiled. This Fixie file has no `#if !JARIBU_MULTI` guard, so CI runs its three tests.
- `ganda repo audit --fix` passed 46 checks with zero failures and three warnings (build-code-style, pull-request-id-token, written-paths).

### Review

- Round 1 (effort 1, roster `general`), reviewed at a9d555f2: 2 suggestions open (M1, M2), no bugs or nits. No disposition yet. A fix pass is needed for M1 and M2.
- M1: a request cancelled while `GetFromJsonAsync` reads the body throws with a linked token, so the span is still an error. The rule does not state this limit.
- M2: the Export readme's list of `InspectorCapture` constants leaves out `CancelledTagName`.
- The restated goal matches the task. No misread recorded.
- The three new tests are recorded as compiled, not as run. CI has to run them.
