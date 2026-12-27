# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: db1118720fc9ee029a226cba55be506c28eb23ee..bc724be824b7fabdde3911eff73b10632d1de3f3
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 2 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: open

- Axis: general
- Location: documentation/topics/devtools.md:16

Opportunity (documentation drift). The page says 'A value that is not an absolute URI throws InvalidOperationException.' After this change any value that is not an absolute HTTP(S) URI throws. The Export readme was updated and this page was missed. Trigger (produced): a reader follows this page and sets localhost:5288, which parses as an absolute URI but now throws. Impact: the page does not explain the error the reader gets. Fix: change the sentence to 'A value that is not an absolute HTTP(S) URI throws InvalidOperationException.' Recurrence: none proposed; this is prose.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-state-devtools-wasm/timewarp-state-dev-tools-wasm.cs:7

Opportunity. Two Design regions no longer match the code this change altered. (1) Lines 6-7 of this file say that outside Development the call returns 'without reading configuration or calling the discovery route'. The builder extension that read configuration was deleted, and the caller now reads configuration and passes the value to ResolveEndpointAsync. The Wasm readme was corrected for this and the Design region was not. (2) source/timewarp-state-devtools-export/timewarp-state-dev-tools-client-config.cs:9-11 says only that an unset variable is 204 and leaves a bad value to the client. The route now returns 204 for an invalid value as well. Trigger (produced): reading either Design region, which counts as intent evidence in later reviews. Impact: the recorded behaviour is wrong. Fix: in the first, say the call returns without calling the discovery route; in the second, say that an unset or invalid variable is 204. Recurrence: none proposed; this is prose.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-devtools-wasm/timewarp-state-devtools-wasm.csproj:19

Opportunity. The deleted builder extension was the only code in this project that used Microsoft.AspNetCore.Components.WebAssembly. No source file uses an AspNetCore type now, so the reference only brings in the dependency injection and logging packages transitively. Impact: small, because the package is meant for WebAssembly apps, which already reference it. Possible fix: reference the dependency injection and logging abstractions directly and update tools/dev-cli/endpoints/nuspec-dependency-allow-list.cs. Wontfix rationale: that changes the published package dependencies, the allow-list and the central package versions, and the card says to change only what it names. Decided by the reviewer; it can be filed separately if wanted.

## Reviewer summary

Round 1 review of task 204 at bc724be8. The code does what the card asks, and I found no bugs. Two small documentation nits are open and need a fix pass; a third nit is recorded as wontfix.

What I confirmed by reading the diff and the code it reaches:
- The endpoint names, the http(s) check and the URL builder now live in one Export file, which Wasm links.
- Each reader keeps its own way to fail: the span exporter throws, the manifest call does nothing, the discovery route returns 204, and the browser ignores the value.
- The unused Wasm registration method and assembly marker are gone. A search of the C# and Razor files in the local TimeWarpEngineering worktrees found no callers, only the old definition in other timewarp-state worktrees.
- The second filter in the server exporter is gone; the shared mapping makes the same checks.
- Type information is resolved once per initialization snapshot, and the early return when it is missing is kept.

Open: M1, documentation/topics/devtools.md still gives the old rule for which values throw. M2, two Design regions describe behaviour this change altered. Wontfix: M3, the Wasm package no longer uses its WebAssembly package reference, but removing it goes beyond the card.

I ran no build, tests or audit. The implementer recorded a clean build and a passing audit (45 passed, 0 failed, 4 warnings). The new and changed tests are recorded only as compiled, not as run, so CI must be green before merge. The restated goal matches the task, so no misread was recorded. I added the round 1 status to Results in work.md.

## Reviewer detail

fix pass needed for open findings M1, M2
