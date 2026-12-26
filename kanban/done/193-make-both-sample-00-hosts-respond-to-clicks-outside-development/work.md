## Goal (implementer restatement)

- Make both sample 00 hosts respond to clicks outside Development.
- RR-consumers-02: Sample 00 server does not respond to clicks when run from build output outside Development. Sample 00 auto has the same setup.
- Copy the static asset setup of sample 04 into the server and auto hosts, and into both tutorials.
- Use `StaticWebAssetsLoader.UseStaticWebAssets` and `MapStaticAssets`.
- Check whether sample 04 still needs its `UseStaticFiles()` call.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

- 2026-12-27, task 193 implementer. Confirmed both programs and both tutorial snippets still use only `UseStaticFiles()`.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T22:45:33Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6a4d73e8-9ce6-4438-9706-402b6d813284, max-turns 80, artifacts verdict.json — 2026-12-26T22:47:35Z

## Results

Sample 00 Server and Auto now load the static web assets manifest and map asset endpoints so Blazor can handle clicks when running from build output in Production. Both tutorials show the same setup. Sample 04 serves its styles, icon, Blazor script and WebAssembly counter through those endpoints, so the redundant `UseStaticFiles()` call was removed.

### How to validate

- Smoke — Run `./bin/dev build` and `./bin/dev verify-samples`. From each host's `bin/Release/net11.0` directory, run `DOTNET_ENVIRONMENT=Production dotnet Sample00Server.dll --urls http://127.0.0.1:5193`, substituting `Sample00Auto.dll` and `Sample04Server.dll` in turn. Open `/counter` in a fresh browser and click **Click me** once. Repeat on Sample 04 at `/counter-wasm`.
- Expect — The count changes from 3 to 8 without a page reload. The Blazor script, app and Bootstrap stylesheets and favicon return HTTP 200.
- `./bin/dev build` passed with zero warnings and errors.
- No test files reference Sample00Server, Sample00Auto or Sample04Server. The end-to-end suite targets a separate test app.
- Playwright in Chromium confirmed 3 → 8 and HTTP 200 for all four assets on Sample 00 Server and Sample 04, including the Sample 04 WebAssembly counter. The first probe expected 0 before the click. The state initializer sets 3, so the corrected probe checked for an increase of five.
- `./bin/dev verify-samples` passed, including the Sample 00 Auto build from the local package feed.
- Playwright in Chromium confirmed 3 → 8 on Sample 00 Auto and HTTP 200 for all four assets in Production.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failures and 4 warnings.

### Review disposition

- Round 1, effort 1, roster `general`, reviewed commit 761508a96cb077ad9e007c4ffb8fd5b7ba8058ca.
- Findings: 0 bugs, 0 suggestions, 0 nits. Open: 0.
- Disposition: clean. The goal restatement matches the task.
- Files: `review/review-framework.md`, `review/round-1/merged.md` (rendered by the host).

## Review

- Round 1: Done
