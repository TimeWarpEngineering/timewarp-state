# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: db1118720fc9ee029a226cba55be506c28eb23ee..bc724be824b7fabdde3911eff73b10632d1de3f3
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: nit — Status: open

- Location: documentation/topics/devtools.md:16

Opportunity (documentation drift). The page says 'A value that is not an absolute URI throws InvalidOperationException.' After this change any value that is not an absolute HTTP(S) URI throws. The Export readme was updated and this page was missed. Trigger (produced): a reader follows this page and sets localhost:5288, which parses as an absolute URI but now throws. Impact: the page does not explain the error the reader gets. Fix: change the sentence to 'A value that is not an absolute HTTP(S) URI throws InvalidOperationException.' Recurrence: none proposed; this is prose.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-state-devtools-wasm/timewarp-state-dev-tools-wasm.cs:7

Opportunity. Two Design regions no longer match the code this change altered. (1) Lines 6-7 of this file say that outside Development the call returns 'without reading configuration or calling the discovery route'. The builder extension that read configuration was deleted, and the caller now reads configuration and passes the value to ResolveEndpointAsync. The Wasm readme was corrected for this and the Design region was not. (2) source/timewarp-state-devtools-export/timewarp-state-dev-tools-client-config.cs:9-11 says only that an unset variable is 204 and leaves a bad value to the client. The route now returns 204 for an invalid value as well. Trigger (produced): reading either Design region, which counts as intent evidence in later reviews. Impact: the recorded behaviour is wrong. Fix: in the first, say the call returns without calling the discovery route; in the second, say that an unset or invalid variable is 204. Recurrence: none proposed; this is prose.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-devtools-wasm/timewarp-state-devtools-wasm.csproj:19

Opportunity. The deleted builder extension was the only code in this project that used Microsoft.AspNetCore.Components.WebAssembly. No source file uses an AspNetCore type now, so the reference only brings in the dependency injection and logging packages transitively. Impact: small, because the package is meant for WebAssembly apps, which already reference it. Possible fix: reference the dependency injection and logging abstractions directly and update tools/dev-cli/endpoints/nuspec-dependency-allow-list.cs. Wontfix rationale: that changes the published package dependencies, the allow-list and the central package versions, and the card says to change only what it names. Decided by the reviewer; it can be filed separately if wanted.

## Reviewer notes

Reviewed the full source and test diff against the card, the implementer's restatement, and the original findings RR-channel-09, RR-channel-11 and RR-channel-15 with the round 2 challenges for 09 and 15 in task 186.

Correctness: the shared parser trims the value and accepts only absolute http and https URIs. The server span exporter throws on anything else, manifest registration adds nothing, the discovery route returns 204, and the browser ignores the value. The URL builder keeps a path base with or without a trailing slash. Browser registration still reduces the endpoint to its origin, and the loopback protection is unchanged in both places. The environment fallback is kept.

Deletions: the Wasm builder extension and assembly marker have no callers in the C# and Razor files of the local org worktrees. The server exporter's filter repeated the checks in SpanIngestMapping.FromActivity, which still has the null check. The test that compared duplicate constants is removed as the original finding proposed, because the constants now forward to one definition.

Telemetry: type information is resolved once and passed to serialization. The skip messages, the return before an activity starts, and the action snapshot path behave as before. A new test counts resolver lookups.

Tests: new cases use localhost:5288 for the span exporter, the manifest, the discovery route and the Wasm registration. Assertions on the removed ShouldExport method were dropped or moved to BuildItem, so no coverage was weakened.

Record: the build and audit are recorded as passing. The tests are recorded as compiled and left to CI, the same practice accepted for task 203, so this is noted as a merge risk and not raised as a finding.

Conclusion: no bugs. Two open nits cover prose that no longer matches the new behaviour, and one nit is wontfix because it is outside the card.
