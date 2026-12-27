## Session

- Implementation: Codex, task 204 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T00:31:43Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session aa9cef10-6001-4784-b815-6cb5bcfd5f62, max-turns 120, artifacts verdict.json — 2026-12-27T00:33:52Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T00:35:49Z

## Goal (implementer restatement)

- Define the endpoint names and URL rules once, and delete unused export code
- **RR-channel-09:** Constructed: a malformed endpoint is accepted without an error.
- **RR-channel-11:** Define the endpoint names and URL rules once.
- **RR-channel-15:** Delete code that nothing uses, and checks that run twice.
- One file in Export holds the variable name, the discovery path, the http(s) check and the URL builder. Wasm links it, as it already links others. Each reader keeps its own way to fail.
- Delete the unused Wasm registration method and assembly marker, and the second filter in the server exporter. Keep the environment fallback.
- **Final wording:** `localhost:5288` parses as an absolute address with the scheme `localhost`. The server accepts it and then fails silently, and the browser rejects it. Fix: One http(s) check shared by all readers. Each keeps its own way to fail.
- **Final wording:** The variable is declared three times, the discovery path twice, and the URL join three times. Tests exist only to keep them equal. Fix: one linked file. The Hosting copies go with RR-channel-10.
- **Fix:** one file in Export with the names, the parser and the URL builder, linked into Wasm the way `inspector-capture.cs` already is.
- **Final wording:** The wasm convenience registration and the assembly marker are unused, and two checks run twice. The environment fallback and the project registration are in use on purpose. Fix: Delete the first two. Keep the filter in the span mapping and drop the one in the server exporter. Resolve type information once.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

Task 203 already removed Hosting. The Wasm marker and builder extension had no code callers. The Export marker still has isolation-test consumers. The Wasm package guide now uses the resolver and service registration directly. Public endpoint constants and URL helpers forward to the linked implementation. Browser configuration still resolves to an authority and discovery retains the app path base.

## Results

Export and Wasm now share endpoint names, HTTP(S) validation and URL construction. A value such as `localhost:5288` fails server span registration immediately, skips manifest and browser registration, and yields HTTP 204 from development discovery. The browser retains its environment fallback and loopback protection. Removed the unused Wasm builder extension and assembly marker, left span filtering in the shared mapping, and reused the initialization snapshot metadata for serialization.

### How to validate

- Smoke with `TIMEWARP_STATE_DEVTOOLS_ENDPOINT=localhost:5288` in each registration path separately, then repeat with `http://localhost:5288` on a loopback host. Initialize a state with snapshots enabled.
- Expect the malformed value to throw only for server spans. Manifest and Wasm registration should add nothing and discovery should return 204. A valid origin should allow both exporters and the manifest publisher to register. Expect one metadata lookup for the initialized state and no activity when metadata is absent.
- `./bin/dev build` passed with zero warnings and errors after correcting two TWA0023 names in the telemetry test.
- `tests/timewarp-state-devtools-tests/client-config-endpoint-tests.cs` compiled. No `#if !JARIBU_MULTI` guard. CI runs this Fixie test file.
- `tests/timewarp-state-devtools-tests/manifest-ingest-tests.cs` compiled. No `#if !JARIBU_MULTI` guard. CI runs this Fixie test file.
- `tests/timewarp-state-devtools-tests/span-exporter-tests.cs` compiled. No `#if !JARIBU_MULTI` guard. CI runs this Fixie test file.
- `tests/timewarp-state-devtools-tests/wasm-exporter-tests.cs` compiled. No `#if !JARIBU_MULTI` guard. CI runs this Fixie test file.
- `tests/timewarp-state-telemetry-tests/initialized-state-snapshot-handler-tests.cs` compiled. No `#if !JARIBU_MULTI` guard. CI runs this Fixie test file.
- `ganda repo audit --fix` passed with 45 checks passed, zero failures and four warnings.

#### Round 1 fixes

- M1. The DevTools topic now specifies an absolute HTTP(S) URI for server span export.
- M2. The Wasm design notes now describe the discovery call skipped outside Development. The server notes document HTTP 204 for an unset or invalid endpoint.
- `./bin/dev build` passed with zero warnings and errors. This prose-only pass changed no test files and the findings named none. The Fixie files listed above run in CI.
- `ganda repo audit --fix` passed with 45 checks passed, zero failures and four warnings.

### Review

- Round 1 (effort 2, roster `general`), reviewed at bc724be8: 2 nits open (M1, M2), 1 nit wontfix (M3). No bugs or suggestions. No disposition yet. A fix pass is needed for M1 and M2.
- M3 is wontfix because dropping the package reference changes the package dependencies, the allow-list and the central versions, and the card says to change only what it names.
- The restated goal matches the task. No misread recorded.
- The new and changed tests are recorded as compiled, not as run. CI has to run them.
- Round 2 (effort 1, roster `general`), reviewed the fix delta bc724be8..2b91f137: M1 and M2 fixed, M3 still wontfix, no new findings. The delta changes one documentation sentence and two Design regions, and no executable code.
- Final counts: bug 0, suggestion 0, nit 2 fixed and 1 wontfix, 0 open.
- Disposition: `accepted-exceptions`, for M3 as explained above. Decided by reviewer-claude.
- Files: `review/review-framework.md`, and `merged.md` and `verdict.json` under `review/round-1/` and `review/round-2/`.
