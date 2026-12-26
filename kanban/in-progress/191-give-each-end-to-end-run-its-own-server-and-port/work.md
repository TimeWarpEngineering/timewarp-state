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

## Session

Confirmed the fixed port in the runner and client, the missing test environment variable, and the HTTP readiness probe. The test configuration already reads SutPort.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T21:50:22Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 21fb40e8-b98c-4225-b3a2-2812c2b23d94, max-turns 80, artifacts verdict.json — 2026-12-26T21:52:35Z

## Results

Each E2E run selects a free loopback port and passes it to Playwright through `SutPort`. The client uses Blazor's current base URI. The runner waits for its own server to announce the requested URL and checks for exit again before accepting a test pass. If another process takes the port before Kestrel binds, the run fails.

### How to validate

- `./bin/dev build` passed with zero warnings and errors.
- `UseHttp=true ./bin/dev e2e --skip-setup` passed all 12 Playwright tests after fixing two TWA0023 naming diagnostics in the scripts. The MSTest project and client entry point are not standalone Jaribu runfiles.
- Smoke with the E2E command above. Expect the server announcement and test process to show the same port. Both used 34799.
- Smoke with an HTTP server holding a loopback port and call `SutHost.Start` for the published app on that URL followed by `WaitUntilReadyAsync`. Expect an exit failure before tests start. A temporary runfile confirmed exit 134 and address already in use on port 40117 while the other server returned HTTP 200 before and after.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failures and 4 warnings.

## Review

- Round 1: Blocked — open M1, M2
