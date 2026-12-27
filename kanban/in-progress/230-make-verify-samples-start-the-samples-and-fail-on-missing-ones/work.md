## Goal (implementer restatement)

Make `verify-samples` start the samples and fail on missing ones
- **RR-delivery-07:** `verify-samples` passes when the sample it should check is missing.
- **RR-x-05:** No check ever starts a sample, and two start-up faults got through.
- Fail when the samples folder, the packaged consumer or the trimmed-publish sample is missing.
- Run samples 07 and 09 and use their exit codes.
- Start each server sample in Production and request the page and `blazor.web.js`. Open the WebAssembly samples in the browser that the end-to-end stage installs.
- **Final wording:** The command succeeds when the samples folder, the packaged consumer or the trimmed-publish sample is missing. Renaming an ordinary sample is still found. Fix: Return a failure for each missing input, with a test for each.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

2026-12-27 · Task 230 implementer in the claimed worktree.

Confirmed that the command returned success on missing inputs and stopped at build/publish. Both console entry points already return a status from their assertions. The telemetry client has no standalone document and uses /counter-wasm on the 04 host. The packaged Auto client uses /counter.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T13:07:48Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 266d86e8-34b5-42b7-beb3-5d2bcd64a27e, max-turns 120, artifacts verdict.json — 2026-12-27T13:10:24Z

- Round 1 fix pass addressed M1–M5. The smoke script classifies projects by SDK and output type, resolves hosted routes through project references and explicitly builds only the telemetry AppHost and action generator. Updated the startup documentation and Playwright version notes.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T13:23:01Z

## Results

`verify-samples` now rejects a missing samples directory, either missing project of the packaged Auto consumer, or a missing trimmed persistence project. It runs the console samples and propagates their exit codes. It checks each Production server's home page and Blazor script, then uses the Chromium installed by E2E to check standalone and hosted browser samples. The Auto counter must advance from 3 to 8 with server negotiation blocked. Unhandled browser errors, a visible Blazor error bar and projects with no startup policy fail verification.

### How to validate

- Smoke with `./bin/dev verify-samples` after the E2E Chromium install. Expect console 07 to print Count=5, console 09 to print Roles=Editor, three servers to serve HTML and JavaScript, and seven browser routes to render without errors and the Auto counter to advance from 3 to 8 before the command exits 0.
- `./bin/dev build` passed with zero warnings and errors.
- `tests/timewarp-state-tests/packaging/sample-inputs-tests.cs` passed all four `SampleInputs_Should_` cases (missing directory, packaged host, packaged client and trimmed project) with `NUGET_PACKAGES="$PWD/artifacts/nuget-packages" dotnet tool run fixie timewarp-state-tests --configuration Release --no-build --tests '*SampleInputs_Should_*'`. Used filtered Fixie because the file has no `#if !JARIBU_MULTI` guard and `./bin/dev test` has no files parameter.
- Temporarily threw from the Auto client's Main and rebuilt the sample. `dotnet run --file scripts/sample-smoke.cs -- $(find samples/00*/auto -name '*.csproj')` failed at the interaction despite the prerendered heading. Restored the client source before the gates.
- Ran the installed `verify-samples` in isolated fixtures missing the samples directory, Auto host, Auto client or persistence project. All four exited 1 and identified the missing path.
- `./bin/dev verify-samples` passed after restoring the Auto client. Six packaging checks passed, both consoles exited 0, all three Production hosts served the page and script, and seven routes rendered in Chromium including the Auto counter interaction.
- A temporary unknown hosted WebAssembly project passed to `dotnet run --file scripts/sample-smoke.cs` failed with `No hosted route` as expected.
- `dotnet run --file scripts/e2e.cs -- --help` passed, confirming the existing runner compiles with the shared host.
- `ganda repo audit --fix` passed with 45 checks passed, zero failures and four warnings.

### Review

- Round 1 (effort 2, roster `general`, reviewed 2db66bea): fix pass needed. Open: 1 bug (M1), 3 suggestions (M2, M3, M4), 1 nit (M5). No disposition yet. See `review/round-1/`.
- Targeted check for M1: started the already-built `Sample00Auto.dll` in Production and fetched `/counter` with curl. `<h1>Counter</h1>` was in the response with no browser or WebAssembly running.
- Round 2 (effort 2, roster `general`, reviewed 4994503e, scope the fix delta since 48459e6c): no new findings. Final counts: 1 bug, 3 suggestions and 1 nit, all fixed. 0 open, 0 wontfix.
- Disposition: `clean` after 2 rounds. See `review/review-framework.md` and `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Done
