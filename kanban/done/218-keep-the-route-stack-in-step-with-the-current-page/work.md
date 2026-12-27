## Goal (implementer restatement)

Keep the route stack in step with the current page
- **RR-plus-03:** `RouteState` can run without its reconciler, and nothing reports it.
- **RR-plus-04:** The top of the route stack is not always the current page.
- **RR-plus-08:** Constructed: `PushRouteInfo` can store one page's URL with another page's title.
- **RR-plus-17:** Delete code that nothing uses.
- Leave one constructor for the container, the one that needs the reconciler. A host that forgets `AddTimeWarpStateRouting()` then gets a clear error.
- Record the route when the URL or the title changes. `GoBack` first compares the top entry with the current address.
- Read the address and the title in one script call, and discard a stale result before changing the stack.
- Then delete the page notifier.
**Affects `timewarp-architecture`:** it never calls `AddTimeWarpStateRouting()`, so it must add that call when it upgrades.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session
- 2026-12-27, resumed after round 5. Both evidence corrections were already pushed and no open finding remained.
- 2026-12-27, fix pass 5. Confirmed the goal and each item above against task.md. M5 applies RR-plus-03 to sample 02 and the setup examples for samples 02 and 03.
- 2026-12-27, fix pass 4. Rechecked the goal and all items above against task.md. Reproduced the missing reconciler in the Plus host that validates services without persistence (RR-plus-03).
- 2026-12-27, M4. Rechecked the goal above against task.md. Validate that the Plus package ships the initializer needed to reject stale route titles.
- 2026-12-27, resumed after the evidence gate. Confirmed that commit 189a0917 already addressed M1 through M3 and the product and test files are unchanged.
- 2026-12-27, fix pass for M1, M2 and M3. Confirmed the goal and all items above against task.md.
- 2026-12-27, resumed to correct the route screenshot coverage. Removed the deleted notifier from the list and reused both original screenshots. No product or test files changed on resume.

- 2026-12-27, task 218 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:48:10Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:48:52Z
- Evidence gate: parked at the evidence gate: 2 of 4 changed UI files are not covered yet: missing source/timewarp-state-plus/features/routing/components/TwPageTitle.razor (evidence/tw-page-title.png), missing source/timewarp-state-plus/wwwroot/js/document-title.js (evidence/document-title.png)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:26:44Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8cafc7e0-fa69-4590-a212-4e7c069b685c, max-turns 120, artifacts verdict.json — 2026-12-27T11:30:27Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:38:27Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:39:08Z
- Evidence gate: parked at the evidence gate: 1 of 5 changed UI files are not covered yet: missing source/timewarp-state-plus/wwwroot/TimeWarp.State.Plus.lib.module.js (evidence/time-warp-state-plus-lib-module.png)
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:42:27Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:50:12Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:55:56Z
- Conflict: verify found origin/master (415b3083e) conflicting in tests/timewarp-state-packaging-tests/nupkg-content-tests.cs, tests/timewarp-state-packaging-tests/package-files.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T11:50:21Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T12:04:06Z
- Implement oracle: implement-fix-5 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T12:10:14Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T12:33:23Z

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Blocked — open M4
- Round 3: Done
- Round 4: Blocked — open M5
- Round 5: Done
## Notes

- Confirmed the findings against the claimed tree. Task 186 assigns the two template suites to Plus and test-app architecture. Kept the download script, theme, absence test and timers. Moved the repro boundaries and clone setup onto real pushes.
- The first browser run showed that query-only navigation can skip the parent render. TwPageTitle now requests a render on LocationChanged and stops listening on disposal. The repeated browser check passed.
- The test app logs a Blazor warning about its static HeadOutlet and interactive content. The route stack showed the expected browser titles in the smoke test. Hosts need an interactive outlet for interactive document title changes.

## Results

RouteState now requires the location reconciler. TwPageTitle records changes to the browser address or title, and PushRouteInfo rejects stale browser reads before editing history. Browser reads wait for enhanced navigation to finish so the outgoing title cannot be paired with the destination address. CanGoBack, GoBack and breadcrumb links count from the current address even before its entry is recorded. Removed the page notifier, unused cache interface, unread assembly property, template examples and duplicate packaging setting. Packaging tests require the fingerprinted Plus initializer and its matching manifest entry. Sample 02 now registers routing, and both WebAssembly walkthroughs show how to register the reconciler when scanning Plus. Hosts including timewarp-architecture must call AddTimeWarpStateRouting() when upgrading.

### Review

- Round 1, effort 2, roster general: 2 bugs and 1 suggestion open (M1, M2, M3). The fix pass addressed M1 with a Blazor initializer and a delayed Home regression, M2 with one back index shared across clones and navigation controls, and M3 with pending-read, unsubscription and step-count tests.
- Round 2, effort 2, roster general: M1, M2 and M3 fixed. 1 new bug open (M4): the new Plus JavaScript initializer is not in the package file list that task 226 added on master, so packing fails once the two are merged. M4 addressed by applying just the two packaging test changes from 35fc132f and extending them for the initializer. The verify fix brought origin/master 415b3083e into the task branch and retained both the Plus initializer checks and the embedded symbol checks for each DLL.
- Round 3, effort 3, roster general: M4 fixed and no new findings. Final counts are 3 bugs and 1 suggestion fixed, 0 open, 0 wontfix. Disposition: clean. Records are in `review/review-framework.md` and `review/round-3/merged.md`. CI must still run the unit and end-to-end suites before merge.
- Round 4, effort 3, roster general: the Plus host test fix is correct. 1 new bug open (M5): sample 02 scans the Plus assembly without calling AddTimeWarpStateRouting(), so it no longer starts in Development. Its overview and the sample 03 overview omit the call too. Counts are 1 bug open, 3 bugs and 1 suggestion fixed, 0 wontfix. Fix pass 5 addressed M5 in the sample host and both setup examples.
- Round 5, effort 1, roster general: M5 fixed. 1 new nit recorded as wontfix (M6): the Design region in the sample 02 program.cs does not mention the new routing call. Final counts are 4 bugs and 1 suggestion fixed, 1 nit wontfix, 0 open. Disposition: accepted-exceptions. The overview explains the call, so the omission does not hold the walk. Local CI has not been repeated since the round 3 failure and must pass before merge.

### How to validate

- Fix pass 5 (M5). `./bin/dev build` passed with zero warnings and errors after moving the extension import to global-usings.cs to resolve TW0007. No test file changed or targets Sample02Wasm. The finding calls for a browser check.
- Smoke with `ASPNETCORE_ENVIRONMENT=Development dotnet run --project samples/02-action-tracking/wasm/sample-02-wasm --no-build -c Release --no-launch-profile -- --urls http://localhost:5992`. Open Home and then /demo in Chromium and start the two-second action. Expect Home to render, the action to become active and then idle, and the Blazor error bar to stay hidden. Playwright passed with no reconciler error. The existing Sample02Wasm.styles.css link returned 404.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failed and 4 warnings.

- Fix pass 4. No product change: the Plus test host now registers routing because its assembly scan includes RouteState. Both files below lack a standalone JARIBU_MULTI guard, so the checks used the built Fixie assemblies. CI also runs them.
- `./bin/dev build` passed with zero warnings and errors.
- Smoke for `plus-host-tests.cs` with `dotnet tests/timewarp-state-plus-tests/bin/Release/net11.0/TimeWarp.State.Plus.Tests.dll`. Expect service validation to pass without persistence. All 70 passed, including ValidateOnBuild_Without_Persistence, which failed before the fix.
- Smoke for `wasm-exporter-tests.cs` with `dotnet tests/timewarp-state-devtools-tests/bin/Release/net11.0/TimeWarp.State.DevTools.Tests.dll`. Expect the simulated inspector outage to log an exception. All 56 passed.
- Fix pass 4 `ganda repo audit --fix` passed with 45 checks passed, 0 failed and 4 warnings.

- After resolving the conflicts with 415b3083e, `./bin/dev build` passed with zero warnings and errors.
- Smoke with `./bin/dev pack`. Expect the Plus initializer and embedded DLL symbols to pass together. All seven packages verified and all six tests passed.
- `nupkg-content-tests.cs` ran through pack and checked the manifest pairing and embedded symbols. No standalone JARIBU_MULTI guard.
- `package-files.cs` ran as the helper for the package layout and fingerprint tests. No standalone JARIBU_MULTI guard.
- After synchronization, `ganda repo audit --fix` reported 45 passed, 0 failed and 4 warnings.

- M4 build with `./bin/dev build` passed with zero warnings and errors.
- Smoke with `./bin/dev pack`. Expect the Plus initializer to be present once under staticwebassets and paired with _content/TimeWarp.State.Plus. All seven packages verified and all six tests passed.
- `nupkg-content-tests.cs` ran through pack, including the positive fingerprint and wrong-package and wrong-name cases. No standalone JARIBU_MULTI guard.
- `package-files.cs` compiled as a helper for the pack tests. No standalone JARIBU_MULTI guard.
- M4 `ganda repo audit --fix` passed with 46 checks passed, 0 failed and 3 warnings (build-code-style, pull-request-id-token and written-paths).

- No product change: this resume corrects the existing delayed Home screenshot coverage. The full initializer filename matches the changed JavaScript file. The earlier build and browser checks apply to the same code.

- Smoke with `./bin/dev run --http -- --no-build --configuration Release --urls http://localhost:5218`. Visit Change Route, Counter, JavaScript Interop and Go Back. Expect four matching addresses and titles and Go Back 2 to reach Counter. Playwright passed. [Route stack](evidence/routes.png)
- Smoke in the routing WASM sample by visiting Home, Counter and then `/counter?id=2` using Blazor.navigateTo. Expect the previous Counter address to be linked, the new one marked current and the Home link to collapse the trail. Playwright passed. [Breadcrumb](evidence/tw-breadcrumb.png)
- `./bin/dev build` passed with zero warnings and errors on the round 1 fix pass after correcting analyzer naming and comment diagnostics.
- `./bin/dev --capabilities` shows no test files parameter. The following test files compiled with the build and have no standalone JARIBU_MULTI guard. CI runs them.
- `go-back-navigation-commit-tests.cs` — CI for committed navigation, missing registration, pending pages, one-entry CanGoBack, clone behavior, breadcrumb steps and depth boundaries.
- `go-back-navigation-commit-doubles.cs` — supporting doubles compiled with the suite.
- `push-route-info-tests.cs` — CI for stale navigation and browser mismatches.
- `route-render-tests.cs` — CI for URL, title, unchanged renders, disposal during a read, unsubscription and superseded reads.
- `routes-state-clone-tests.cs` — CI for clone identity and ordering.
- `tw-breadcrumb-style-tests.cs` — CI for isolated markup and CSS.
- `go-back-page-tests.cs` — CI for delayed Home and title/URL pairs across back navigation.
- Smoke in WebAssembly with Playwright by visiting Counter, delaying Home by 500 or 650 ms and then opening Go Back. Expect Counter only at /CounterPage. Both runs passed. [Delayed Home](evidence/tw-page-title.png)
- Smoke by visiting Counter then Services in a fresh app and clicking the menu back arrow. Expect it to be enabled and return to Counter. Playwright passed.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failed and 4 warnings after adding the initializer Purpose region. The evidence-only resume returned the same counts. All three screenshots exist and every coverage name matches an added or modified file.

- No product change: the product and tests match e8c9ab72. The build and targeted checks above still apply.
- Smoke checked the coverage names against added and modified UI paths in the branch diff. Expect all five paths to match and all three linked PNGs to exist. Both checks passed.
- After round 5, `ganda repo audit --fix` passed with 45 checks passed, 0 failed and 4 warnings. It changed no files.
