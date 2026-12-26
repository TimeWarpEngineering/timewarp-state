## Goal (implementer restatement)

- Delete the older State inspector and its two packages
- **RR-x-02:** The State inspector still exists in timewarp-state, with the same faults.
- The AppHost of sample 04 starts this viewer. Give it another way to show spans, such as the Aspire dashboard. The retirement plan in task 176 does not allow a reference to `TimeWarp.DevTools.*` here.
- The exporter tests post to the test server of the viewer. Give them a small stand-in endpoint. A later task on sending to the viewer uses it too.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.
- Before deleting, repeat the search for projects that reference the two packages.
- Delete the older inspector and its two packages in timewarp-state instead of fixing it there.
- Then correct the passage in RR-delivery-12 that says they stay.
- Read RR-channel-10 in repo-review/disposition.md there first.

## Session

2026-12-27, task 189. Read task 186 RR-channel-10. Searched sibling master project and props files for the App and Hosting ids and project paths. Only this repository's AppHost, viewer packages and tests reference them. The architecture dev-tools-host references TimeWarp.DevTools.State. Sample 04 already enables OTLP when Aspire supplies the endpoint.

RR-delivery-12 correction for timewarp-dev-tools task 070 (readme and writing-a-plugin): the template host already composes TimeWarp.DevTools.State. TimeWarp.State retires App and Hosting in task 189. Those two passages are in the other repository and belong to its existing documentation task.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T21:08:11Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session f1eaccbd-8b28-463b-9bec-2311f8e0def6, max-turns 200, artifacts verdict.json — 2026-12-26T21:11:11Z

## Results

Removed the duplicate Blazor State inspector and retired the App and Hosting packages. Sample 04 now shows server actions in the Aspire dashboard through its existing OTLP exporter. The Export and Wasm packages remain available for an external viewer. Browser tests capture the posted JSON in memory, and manifest tests use the inspected-app fixture.

### How to validate

- Smoke — Run `dotnet run --project samples/04-telemetry/apphost/sample-04-apphost.csproj`, open the server's `/counter`, click **Click me** and open the click event in Aspire Traces.
- Expect — One server resource and two spans, with `CounterState.IncrementCountActionSet.Action` nested under the click. Confirmed with Playwright in the [dashboard trace](evidence/traces-detail-77dac792a2712d12b1aa407374a629f8.png). The retired pages no longer have routes to capture.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` succeeded after the package allow-list change.
- `./bin/dev build` passed with 0 warnings and 0 errors after correcting TWA0023 names in the test helper and callers.
- `./bin/dev --capabilities` lists no test file parameter. These Fixie files have no `#if !JARIBU_MULTI` guard. CI runs them as assemblies. Local runs used the built Release assemblies in sequence.
- `dotnet tests/timewarp-state-devtools-tests/bin/Release/net11.0/TimeWarp.State.DevTools.Tests.dll` passed all 51 tests.
- `ingest-schema-tests.cs` passed the schema and writer checks.
- `manifest-ingest-tests.cs` passed the publisher checks with the fixture assembly.
- `wasm-exporter-tests.cs` passed the browser post and filtering checks using `span-ingest-handler.cs`.
- `global-usings.cs` compiled with the DevTools tests.
- `dotnet tests/timewarp-state-packaging-tests/bin/Release/net11.0/timewarp-state-packaging-tests.dll` passed all 4 tests in `nupkg-content-tests.cs` against seven packages. App and Hosting were absent.
- `ganda repo audit --fix` passed 45 checks with 0 failures and 4 advisories covering code style, another live kitchen, OIDC scope and unmatched paths.

### Review

- Round 1, effort 3, roster `general`, on commit 61860b36.
- Findings: 0 open, 0 fixed, 1 wontfix (nit).
- Disposition: `accepted-exceptions`. M1: the comment at `.editorconfig:301` still counts a DevTools timestamp that went with the viewer. The rule setting stays correct for the weather dates, so a fix pass is not worth it. Edit the comment the next time that block changes.
- Files: `review/review-framework.md` and `review/round-1/`.

## Review

- Round 1: Done
