## Session

- 2026-12-27 · Task 199 implementation
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:02:45Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e8d253fb-6503-489a-a4cd-3bae9ed8d677, max-turns 120, artifacts verdict.json — 2026-12-27T05:05:54Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:09:23Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:13:16Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:28:04Z

## Goal (implementer restatement)

Announce a state loaded from storage, and delete the old storage key fallback
- **RR-x-03:** When a state is loaded from storage, nothing announces the change.
- **RR-plus-15:** Delete the fallback to old storage keys.
- Publish one notification after a successful load. Declare it in core, next to `StateInitializedNotification`, because Blazor and Telemetry do not reference Plus.
- Blazor re-renders on it. Telemetry records a snapshot, which today is missing only after an explicit reload.
- Delete waits that exist only to refresh the display. Keep waits that make the first displayed value the loaded one.
- Delete the fallback to old storage keys, and the text in sample 05 that explains it. Two states with the same short name can load each other's data through it. Entries saved under old keys are lost.
- **Fix:** read only the full name. Remove the case-insensitive JSON copy, which exists for the same old entries.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Blocked — open M6, M7
- Round 3: Done
- Round 4: Done
## Notes

Sample 05 and the two persistence test pages gate their first displayed values and controls on initialization. All three waits serve that purpose. No refresh-only wait remained. The generated test app includes the load publication method and Blazor render handler.

## Results

Successful automatic loads and explicit reloads publish one `StateLoadedNotification` after the store accepts the replacement. Blazor refreshes subscribers and Telemetry records a snapshot when enabled. Empty reads and rejected replacements stay silent. Persistence reads only full type names and uses the configured JSON options directly. Old short-key entries are ignored. The DevTools contract exposes `InspectorCapture.LoadKind` for the action and kind tags on loaded snapshots.

[Sample 05](evidence/page.png) · [Interactive Auto](evidence/persistence-test-page.png) · [Interactive Server](evidence/server-side-persistence-test-page.png) · [Evidence notes](evidence/readme.md)

### How to validate

- Smoke — In sample 05, save a draft, change its full-name session storage entry and choose Reload from session storage. Repeat with only a short-name entry after a fresh start.
- Expect — Existing subscribers show the replacement and an enabled telemetry listener with state metadata receives a loaded snapshot. A short-name entry leaves the initial value unchanged.
- `./bin/dev build` passed with zero warnings and zero errors.
- `tests/timewarp-state-plus-tests/features/persistence/persistence-round-trip-tests.cs` compiled. CI runs this Fixie file without a standalone runfile guard.
- `tests/timewarp-state-tests/pipeline/render-subscriptions-post-processor-tests.cs` compiled. CI runs this Fixie file without a standalone runfile guard.
- `tests/timewarp-state-telemetry-tests/initialized-state-snapshot-handler-tests.cs` compiled. CI runs this Fixie file without a standalone runfile guard.
- `ganda repo audit --fix` passed 46 checks on the earlier pass, the round 2 fixes and fix pass 4 with no failures and three warnings (build-code-style, pull-request-id-token and written-paths).
- Fix pass Playwright smoke passed. Sample 05 showed the edited session draft after explicit reload and an empty draft after refresh with only the short key. Purple and blue counts survived refresh on Interactive Auto (16, 5) and Interactive Server (21, 8).
- After round 2, `./bin/dev build` passed again with zero warnings and errors. The documentation fixes touched no tests and neither finding named a test file.
- Fix pass 4 reproduced the local CI failure in `Wait_For_The_First_Load_Before_Cloning`. The pending reads used PascalCase JSON. All three now serialize with the client’s configured options so the fixture matches saved data. The assertions still require a previous count of 40 and an incremented count of 41.
- Fix pass 4 `./bin/dev build` passed with zero warnings and errors after correcting the helper parameter name (TWA0023).
- `tests/client-integration-tests/pipeline/persistence-tests.cs` has no standalone runfile guard. `dotnet fixie client-integration-tests -c Release --no-build --tests 'PersistenceTests.*'` passed all 7 cases. CI runs this file with the client suite.

### Review

- Round 1 (effort 2, roster: general, reviewed 93b8e036): 5 open findings, 2 bug (M1 and M3), 2 suggestion (M2 and M4) and 1 nit (M5). No disposition yet; a fix pass is needed. See `review/round-1/`.
- Fix pass addressed M1–M5. Removed obsolete fallback guidance from sample 05 and Plus, clarified the initialization waits, documented loaded snapshots and added assertions for both reload tags. Searched samples, source and documentation for simple names, simple type names and leftover entries.
- Round 2 (effort 2, roster: general, reviewed 13602b34): M1–M5 fixed. 2 new open suggestions, both documentation drift: M6 (`samples/overview.md:45`) and M7 (`documentation/topics/persistence.md:66`). No disposition yet; a fix pass is needed. See `review/round-2/`.
- Addressed M6 and M7. The sample index now describes the full-name key for both operations. The AOT guidance explains that persistence uses the configured options and resolver directly. Verified both statements against the persistence service and post-processor.
- Round 3 (effort 1, roster: general, reviewed 3ea7d422): M6 and M7 fixed, no new findings. Final counts: 0 open, 7 fixed (2 bug, 4 suggestion, 1 nit), 0 wontfix. Disposition: clean. See `review/round-3/`.
- Round 4 (effort 1, roster: general, reviewed 3d4b0f7b): the test fixture fix after the local CI failure is correct and weakens no assertion. No new findings. Final counts: 0 open, 7 fixed (2 bug, 4 suggestion, 1 nit), 0 wontfix. Disposition: clean. A full local CI pass after the fix is not recorded yet. See `review/round-4/`.
