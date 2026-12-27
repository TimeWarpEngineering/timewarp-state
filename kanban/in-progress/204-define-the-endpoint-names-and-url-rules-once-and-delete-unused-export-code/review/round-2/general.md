# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: bc724be824b7fabdde3911eff73b10632d1de3f3..2b91f1374a209a77ef6584b48f804262918ff17c
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: fixed

- Location: documentation/topics/devtools.md:16

Opportunity (documentation drift). The page said a value that is not an absolute URI throws, but any value that is not an absolute HTTP(S) URI now throws. Trigger (produced): a reader sets localhost:5288, which parses as an absolute URI but throws. Impact: the page did not explain the error. Fixed in 0a863972: the sentence now says 'A value that is not an absolute HTTP(S) URI throws InvalidOperationException', which matches the exporter and the Export readme.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-state-devtools-wasm/timewarp-state-dev-tools-wasm.cs:7

Opportunity. Two Design regions no longer matched the code this change altered: the Wasm one said configuration is not read outside Development, and the one in source/timewarp-state-devtools-export/timewarp-state-dev-tools-client-config.cs said only an unset variable returns 204. Trigger (produced): reading either region as intent evidence. Impact: the recorded behaviour was wrong. Fixed in 0a863972: the first now says the call returns without calling the discovery route, and the second says an unset or invalid variable returns HTTP 204. Both match the code.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-devtools-wasm/timewarp-state-devtools-wasm.csproj:19

Opportunity. The deleted builder extension was the only code in this project that used Microsoft.AspNetCore.Components.WebAssembly, so the reference now only brings in the dependency injection and logging packages transitively. Impact: small, because the package is meant for WebAssembly apps, which already reference it. Possible fix: reference the dependency injection and logging abstractions directly and update tools/dev-cli/endpoints/nuspec-dependency-allow-list.cs. Wontfix rationale: that changes the published package dependencies, the allow-list and the central package versions, and the card says to change only what it names. Decided by the reviewer; it can be filed separately if wanted.

## Reviewer notes

Reviewed the fix delta bc724be8..2b91f137. Outside the kanban folder it changes one sentence in documentation/topics/devtools.md and the Design regions of timewarp-state-dev-tools-client-config.cs and timewarp-state-dev-tools-wasm.cs, with no executable code. Read each new sentence against the code: the discovery route returns NoContent when DevToolsEndpoint.Parse rejects the value, ResolveEndpointAsync returns null outside Development before any discovery call, and the exporter's error text says absolute HTTP(S) URI. All three match. A search of the tracked Markdown and C# files outside kanban found no other current text with the old rule; the beta.17 release notes describe that release and stay as they are. The implementer's record covers the fix pass with a clean build and a passing audit. M1 and M2 are fixed, M3 stays wontfix, and there are no new findings.
