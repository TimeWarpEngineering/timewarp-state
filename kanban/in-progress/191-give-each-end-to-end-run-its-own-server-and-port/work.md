## Goal (implementer restatement)

- Give each end-to-end run its own server and port.
- RR-delivery-01: Two end-to-end runs at the same time can test the wrong build and record a pass.
- Pick a free port per run and pass it as `SutPort`.
- Remove the fixed 7011 from `tests/test-app/test-app-client/program.cs:69`.
- Count the server as ready only when its own output says that it is listening.
- Fail when its process has exited.
- `SutHost` refuses a port that another process already answers on.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.
- M1: Delete the unused client UseHttp setting and the steps that feed it. Keep UseHttp in e2e.cs and on the dotnet test child.
- M2: Change "inherits it" to "inherits them".

## Session

Confirmed the fixed port in the runner and client, the missing test environment variable, and the HTTP readiness probe. The test configuration already reads SutPort.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T21:50:22Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 21fb40e8-b98c-4225-b3a2-2812c2b23d94, max-turns 80, artifacts verdict.json — 2026-12-26T21:52:35Z

- Fix pass 2 addressed M1 by removing the settings rewrite, its unused helpers, the configuration parameter and the server flag. M2 clarifies that the test host inherits both variables.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T22:00:31Z

## Results

Each E2E run selects a free loopback port and passes it to Playwright through `SutPort`. The client uses Blazor's current base URI, so the runner no longer rewrites tracked client settings. The runner waits for its own server to announce the requested URL and checks for exit again before accepting a test pass. If another process takes the port before Kestrel binds, the run fails.

### How to validate

- `./bin/dev build` passed with zero warnings and errors.
- `UseHttp=true ./bin/dev e2e --skip-setup` passed all 12 Playwright tests in the original pass. On the fix pass, 11 passed and TestGoBack reached CounterPage instead of JavaScriptInteropPage on port 33529. The MSTest project and script helpers are not standalone Jaribu runfiles.
- Smoke with the E2E command above. Expect the server announcement and test process to show the same port. Both used 34799 in the original pass and 33529 in the fix pass.
- A temporary runfile invoked the same RunTestsAgainstSut against the unchanged published binaries on port 41981. All 12 tests passed. The navigation failure did not reproduce.
- Expect no UseHttp key in client appsettings.json and no changes to the file during either run. `sha256sum --check artifacts/191-settings.sha256` passed after both runs. HTTPS was not exercised because the development certificate is untrusted.
- Smoke with an HTTP server holding a loopback port and call `SutHost.Start` for the published app on that URL followed by `WaitUntilReadyAsync`. Expect an exit failure before tests start. A temporary runfile confirmed exit 134 and address already in use on port 40117 while the other server returned HTTP 200 before and after.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failures and 4 warnings.

### Review disposition

- Two rounds, effort 1, one `general` reviewer (reviewer-claude, claude-opus-5-6).
- Disposition: `accepted-exceptions`, 0 open. M1 (suggestion) and M2 (nit) are fixed. M3 (nit) is wontfix.
- M3: `scripts/run-test-app.cs:36` still sets `UseHttp`, and the launched server no longer reads it. It has no effect on the run, so it does not hold this walk. Delete the line and its comment at line 12 the next time that script is edited.
- The `TestGoBack` failure in the fix pass matches RR-plus-04 in task 218: `GoBack` counts from the top of the route stack, which may not hold the current page yet. This change does not touch the routing code. The test can fail again, in CI too, until task 218 lands.
- Files: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
