# Work — task 181

## Goal (implementer restatement)

Goal: stop a remotely hosted Blazor WebAssembly app from sending the browser to a collector on the visitor's own loopback interface.

- In `MapTimeWarpStateDevToolsClientConfig`, return HTTP 204 when the configured collector is loopback and the app origin is non-loopback, using the app origin seen by the browser, including forwarded host behind a reverse proxy.
- In `ResolveEndpointAsync`, resolve to null and leave the exporter unconfigured when the advertised collector is loopback and the WebAssembly app origin is non-loopback (covers an older server's advertisement too).
- Cover localhost, IPv4 loopback, and IPv6 loopback.
- Preserve loopback collectors on loopback app origins, legitimate remote collector URLs, and existing behavior when no endpoint is configured.
- Checklist: server guard + remote origin gets 204; browser guard + remote origin with loopback advertisement initializes no exporter; regression coverage for localhost, IPv4, IPv6, local development, remote collectors, and unset configuration.

## Review

- Round 1: Done
- Round 2: Done
## Notes

- Loopback is `Uri.IsLoopback` (localhost, 127.0.0.0/8, `::1`) in both assemblies. The two packages share no code project, so each has a two-line private helper.
- Server: the app origin is `Request.Scheme` + `Request.Host`. `UseForwardedHeaders` rewrites both behind a proxy, so the forwarded host is what the guard sees. A request with no Host header is treated as non-loopback (204 for a loopback collector).
- Browser: the guard runs after normalization for every source (configuration, environment, discovery), not only discovery. A configured loopback collector on a remote origin would cause the same local-network prompt. A null or non-absolute base address skips the check (no app origin to compare).
- Readmes for both packages document the new 204 / null case and the `UseForwardedHeaders` ordering.

## Results

`GET /_timewarp/state-devtools` now returns 204 when the configured collector is loopback (`localhost`, `127.0.0.0/8`, `::1`) and the app origin the browser sees is not loopback. The origin comes from the request scheme and host, so `UseForwardedHeaders` behind Caddy or another proxy supplies the public host. `TimeWarpStateDevToolsWasm.ResolveEndpointAsync` also resolves to null for a loopback collector when the WebAssembly base address is non-loopback, from any source. That also covers a browser loading the advertisement from an older server, so no exporter is registered and no `POST /ingest/spans` reaches the visitor's loopback interface. Loopback collectors on loopback origins, remote collectors, and unset configuration behave as before. Both package readmes describe the new case. The E2E runner (`scripts/e2e-tests.cs`) now pins `BROWSER=chromium` on the `dotnet test` child, so a desktop shell's `BROWSER` launcher value no longer fails every Playwright test in setup.

### How to validate

Smoke: run `dotnet fixie timewarp-state-devtools-tests --configuration Release --no-build --tests "*TimeWarpStateDevToolsClientConfigEndpoint_Should*"` and the same with `"*DevToolsWasmExporter_Should*"` after `./bin/dev build`.
Expect: 8 and 16 passing tests, including `ReturnNoContentForALoopbackCollectorOnARemoteOrigin`, `ReturnNoContentForALoopbackCollectorBehindAForwardedRemoteHost`, `AdvertiseALoopbackCollectorToALoopbackOrigin`, `AdvertiseARemoteCollectorToARemoteOrigin`, `RegisterNoExporterForADiscoveredLoopbackCollectorOnARemoteOrigin`, `IgnoreAConfiguredLoopbackCollectorOnARemoteOrigin`, `KeepALoopbackCollectorOnALoopbackOrigin`, `KeepARemoteCollectorOnARemoteOrigin`.

Manual: with the sample-04 app served at a non-loopback host in Development and `TIMEWARP_STATE_DEVTOOLS_ENDPOINT=http://localhost:46617`, `GET /_timewarp/state-devtools` returns 204 and the browser shows no local network access prompt after a WASM action.

### Gates

- `./bin/dev build` — succeeded, 0 warnings, 0 errors.
- `tests/timewarp-state-devtools-tests/client-config-endpoint-tests.cs` — not a standalone runfile (Fixie project, `./bin/dev test` has no `files` parameter). Ran its class with `dotnet fixie timewarp-state-devtools-tests --configuration Release --no-build --tests "*TimeWarpStateDevToolsClientConfigEndpoint_Should*"`: 8 passed. CI runs the full project.
- `tests/timewarp-state-devtools-tests/wasm-exporter-tests.cs` — not a standalone runfile. Ran `--tests "*DevToolsWasmExporter_Should*"`: 16 passed. CI runs the full project.
- `tests/timewarp-state-devtools-tests/global-usings.cs` — adds `Microsoft.AspNetCore.HttpOverrides`; covered by the build.
- `ganda repo audit --fix` — 45 passed, 0 failed, 0 warnings; no fixes applied.

### Fix pass 2 (local CI E2E failure)

- Finding: local CI `dev ci` failed at E2E. All 12 Playwright tests failed in `PlaywrightSetup` with `Invalid browser name from 'BROWSER' environment variable ... Actual browser: 'omarchy-launch-browser'`. The host shell sets `BROWSER` to a desktop launcher; the Playwright MSTest adapter reads it ahead of the runsettings `BrowserName`. Not caused by the task 181 product change.
- Fix: `scripts/e2e-tests.cs` sets `BROWSER=chromium` on the `dotnet test` child (the browser `chrome.runsettings` names and the browser step installs) and prints it in the `Executing:` line.
- `./bin/dev build` — succeeded, 0 warnings, 0 errors.
- `./bin/dev e2e` before the fix, `BROWSER=omarchy-launch-browser` — 12 failed, 0 passed (reproduced).
- `env -u BROWSER ./bin/dev e2e --skip-setup` before the fix — 12 passed (confirms the cause).
- `./bin/dev e2e --skip-setup` after the fix, `BROWSER=omarchy-launch-browser` still set — 12 passed, 0 failed.
- `ganda repo audit --fix` — 45 passed, 0 failed, 0 warnings; no fixes applied.

Smoke (E2E): run `./bin/dev e2e` in a shell where `BROWSER` is set to a non-Playwright value.
Expect: the `Executing:` line shows `BROWSER=chromium`, and 12 of 12 E2E tests pass.

### Review

Round 1 (general, effort 2) concluded clean with zero bugs, suggestions or nits and zero open, fixed or wontfix findings. The original task and restatement agree. Reviewed the forwarded host path, sample 04 registration, older server discovery, regression tests and recorded gates. The host records the review in `review/review-framework.md`, `review/round-1/merged.md` and `review/round-1/verdict.json`.

Round 2 (general, effort 1) concluded clean. Across both rounds there were zero bugs, suggestions or nits and zero open, fixed or wontfix findings. The runner sets Chromium only for the test child, matching the installer and Chrome settings. The recorded run passed all 12 tests with the original desktop launcher still set in the parent shell. The host records this round in `review/round-2/merged.md` and `review/round-2/verdict.json`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 3ddb9f0b-1afd-44b4-b0c0-fd14343b9358, max-turns 500, Done — 2026-12-21T12:03:34Z
- Review oracle round 1, Codex general reviewer, effort 2, session 01a2987c-c424-7561-b876-68b5cc463f2b, uncapped. Read-only consumer search assisted by consumers.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts verdict.json — 2026-12-21T12:04:56Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 489e0aa2-51c2-4ecf-8108-1f1c51ff8df1, max-turns 500, Done — 2026-12-21T12:19:25Z
- Review oracle round 2, Codex general reviewer, effort 1, session 01a2988b-496e-73c3-a577-4490732d9ac9, uncapped. The record helper checked validation coverage.
