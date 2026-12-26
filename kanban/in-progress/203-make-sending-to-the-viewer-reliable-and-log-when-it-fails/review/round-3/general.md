# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: ac9152834d2706e27da8fdabbaa67b422b1b74e9..c204d17d0be1bef493d9c03e67c68d3e6a691847
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-devtools-export/dev-tools-batch-processor.cs:22

Violation in round 1: a normal shutdown could log a failure warning, because the OpenTelemetry worker drains its queue before the exporter is disposed. Fixed in round 2: DevToolsBatchProcessor.OnShutdown stops logging before the drain starts, and a test covers a provider shutdown with a queued span and a closed port. This code did not change in round 3.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-state-devtools-export/ingest-log.cs:57

Violation in round 1: the browser exporter's failure and recovery messages went to Trace and were not visible. Fixed in round 2: the wasm build writes failures to Terminal.Error and recoveries to Terminal.Out, with a test for one failure and one recovery. This code did not change in round 3.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-devtools-export/dev-tools-manifest-publisher.cs:63

Opportunity in round 1: refused connections used up the five manifest attempts in about two seconds. Fixed in round 2: a 15-second deadline bounds the retry, with a test that opens the listener three seconds late. This code did not change in round 3.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-state-devtools-export/timewarp-state-dev-tools-export.cs:25

Violation in round 1: the comment named serviceProvider instead of serviceCollection. Fixed in round 2: it now names serviceCollection.

### M5 — Severity: nit — Status: fixed

- Location: source/timewarp-state-devtools-wasm/dev-tools-wasm-exporter.cs:10

Violation in round 1: the Design sentence gave silent shutdown as the reason a stopped inspector cannot throw into the app. Fixed in round 2: the caught failures, the logging and the quiet shutdown are now stated separately.

### M6 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-devtools-export/dev-tools-span-exporter.cs:124

Violation, constructed. A span too large to send sets the same Failed flag as an unreachable viewer, so the next successful post logs 'recovered' and the next oversized span warns again. Trigger (constructed): repeated spans over 1 MiB, while MaxSnapshotChars defaults to 16,384 and round 1 found no override in the org repos it searched. Impact: repeated warning and recovery pairs while the viewer is healthy. Fix if it ever matters: report an oversized span once, separately from the outage flag. Rationale: constructed trigger, recorded once; does not block.

### M7 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/nuspec-dependency-allow-list.cs:56

Violation in round 2: the M2 fix added a public PackageReference to TimeWarp.Terminal, but the TimeWarp.State.DevTools.Wasm allow-list entry did not include it, so the allow-list test and dev pack would fail. Fixed: the entry now lists TimeWarp.Terminal and matches both public references in the wasm csproj. This is a deliberate dependency change, not a weakened check: work.md records the reason (browser Trace output is invisible, and BannedSymbols.txt bans System.Console in favor of TimeWarp.Terminal). work.md also records all six allow-list tests passing.

## Reviewer notes

Reviewed the delta ac915283..c204d17d against M7, the task and the restated goal. The product change is one added line in the nuspec dependency allow-list. I compared it with the wasm csproj, whose public package references are Microsoft.AspNetCore.Components.WebAssembly and TimeWarp.Terminal; both are now allowed. The unit test and dev pack use this same list, and the packaging layout test does not list dependencies, so no second list needs the change. The current docs that describe the wasm package say it has no OpenTelemetry reference, which is still true. The added allow-list entry is not a silenced check, because work.md states the new dependency and its reason. The recorded results cover the change with a passing build, the six allow-list tests and the audit. No new findings. M1 to M5 and M7 are fixed, and M6 stays wontfix as a constructed trigger.
