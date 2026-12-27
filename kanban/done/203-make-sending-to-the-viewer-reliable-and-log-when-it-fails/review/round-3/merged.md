# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: ac9152834d2706e27da8fdabbaa67b422b1b74e9..c204d17d0be1bef493d9c03e67c68d3e6a691847
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-devtools-export/dev-tools-batch-processor.cs:22

Violation in round 1: a normal shutdown could log a failure warning, because the OpenTelemetry worker drains its queue before the exporter is disposed. Fixed in round 2: DevToolsBatchProcessor.OnShutdown stops logging before the drain starts, and a test covers a provider shutdown with a queued span and a closed port. This code did not change in round 3.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-devtools-export/ingest-log.cs:57

Violation in round 1: the browser exporter's failure and recovery messages went to Trace and were not visible. Fixed in round 2: the wasm build writes failures to Terminal.Error and recoveries to Terminal.Out, with a test for one failure and one recovery. This code did not change in round 3.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-devtools-export/dev-tools-manifest-publisher.cs:63

Opportunity in round 1: refused connections used up the five manifest attempts in about two seconds. Fixed in round 2: a 15-second deadline bounds the retry, with a test that opens the listener three seconds late. This code did not change in round 3.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-state-devtools-export/timewarp-state-dev-tools-export.cs:25

Violation in round 1: the comment named serviceProvider instead of serviceCollection. Fixed in round 2: it now names serviceCollection.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-state-devtools-wasm/dev-tools-wasm-exporter.cs:10

Violation in round 1: the Design sentence gave silent shutdown as the reason a stopped inspector cannot throw into the app. Fixed in round 2: the caught failures, the logging and the quiet shutdown are now stated separately.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-devtools-export/dev-tools-span-exporter.cs:124

Violation, constructed. A span too large to send sets the same Failed flag as an unreachable viewer, so the next successful post logs 'recovered' and the next oversized span warns again. Trigger (constructed): repeated spans over 1 MiB, while MaxSnapshotChars defaults to 16,384 and round 1 found no override in the org repos it searched. Impact: repeated warning and recovery pairs while the viewer is healthy. Fix if it ever matters: report an oversized span once, separately from the outage flag. Rationale: constructed trigger, recorded once; does not block.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/nuspec-dependency-allow-list.cs:56

Violation in round 2: the M2 fix added a public PackageReference to TimeWarp.Terminal, but the TimeWarp.State.DevTools.Wasm allow-list entry did not include it, so the allow-list test and dev pack would fail. Fixed: the entry now lists TimeWarp.Terminal and matches both public references in the wasm csproj. This is a deliberate dependency change, not a weakened check: work.md records the reason (browser Trace output is invisible, and BannedSymbols.txt bans System.Console in favor of TimeWarp.Terminal). work.md also records all six allow-list tests passing.

## Reviewer summary

Round 3 review of task 203 at c204d17d, covering the fix delta since ac915283. No findings are open. The only product change is one line that adds TimeWarp.Terminal to the TimeWarp.State.DevTools.Wasm entry in tools/dev-cli/endpoints/nuspec-dependency-allow-list.cs. That fixes M7, and the entry now matches both public package references in the wasm csproj. I found no new problems. M1 to M5 stay fixed because the code they cover did not change in this delta. M6 stays wontfix because its trigger is constructed, so the disposition is accepted-exceptions.

I did not run the build, tests, audit or hooks, and I ran no targeted check. The implementer's record shows a passing build, a passing audit (45 passed, 0 failed, 4 warnings) and all six allow-list tests passing.

Remaining risks: the record shows no local run of the timewarp-state-devtools-tests suite, which holds the retry, shutdown and browser console tests, so CI is the first recorded run. The browser console output has not been seen in a real Blazor page. The branch is 5 commits behind master.

I added the round 3 result, final counts and disposition to work.md. The restated goal matches the task, so no misread was recorded.
