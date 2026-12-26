# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 7d95c372f83a0acc76526a54dbe30bba25a48fe8..ac9152834d2706e27da8fdabbaa67b422b1b74e9
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-devtools-export/dev-tools-batch-processor.cs:22

Violation in round 1: a normal shutdown could log a failure warning, because the OpenTelemetry worker drains its queue before the exporter is disposed. Fixed: DevToolsBatchProcessor.OnShutdown calls StopLogging before base.OnShutdown, and IngestLog.Failure and Record log nothing once stopping. The decompiled OpenTelemetry 1.22.0 BatchExportProcessor.OnShutdown confirms that the drain happens inside the base call. AddTimeWarpStateDevTools registers the new processor, and a new test shuts a provider down with a queued span against a closed port.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-devtools-export/ingest-log.cs:57

Violation in round 1: the browser exporter's failure and recovery messages went to Trace and were not visible. Fixed: the wasm build writes failures to Terminal.Error and recoveries to Terminal.Out. The decompiled TimeWarp.Terminal 2.0.0-beta.10 passes these straight to Console.Error and Console.Out, and its static setup does not touch a console API the browser lacks. The round 1 probe showed Console.Error output appearing under browser-wasm. The Design region and wasm readme match, and a new test expects one failure and one recovery. The dependency this fix added is raised separately as M7.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-devtools-export/dev-tools-manifest-publisher.cs:63

Opportunity in round 1: refused connections used up the five attempts in about two seconds. Fixed: a 15-second deadline linked to the host's stopping token now bounds the retry, with a half-second gap and a two-second request timeout. Reaching the deadline or stopping the host ends the loop quietly. The Design region and readme match, and a new test opens the listener three seconds after start.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-state-devtools-export/timewarp-state-dev-tools-export.cs:25

Violation in round 1: the comment named serviceProvider instead of serviceCollection. Fixed: it now reads 'serviceCollection or assemblies is null.'

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-state-devtools-wasm/dev-tools-wasm-exporter.cs:10

Violation in round 1: the Design sentence gave silent shutdown as the reason a stopped inspector cannot throw into the app. Fixed: the region now says network and HTTP failures are caught, and states the logging and the quiet shutdown separately.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-devtools-export/dev-tools-span-exporter.cs:124

Violation, constructed. A span too large to send sets the same Failed flag as an unreachable viewer, so the next successful post logs 'recovered' and the next oversized span warns again. Trigger (constructed): repeated spans over 1 MiB, while MaxSnapshotChars defaults to 16,384 and round 1 found no override in the org repos it searched. Impact: repeated warning and recovery pairs while the viewer is healthy. Fix if it ever matters: report an oversized span once, separately from the outage flag. Rationale: constructed trigger, recorded once; does not block.

### M7 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state-devtools-wasm/timewarp-state-devtools-wasm.csproj:20

Violation. The fix for M2 adds a public PackageReference to TimeWarp.Terminal, but the TimeWarp.State.DevTools.Wasm entry in tools/dev-cli/endpoints/nuspec-dependency-allow-list.cs still allows only Microsoft.AspNetCore.Components.WebAssembly. Trigger (produced): any test or pack run on this branch. The test AllowEachPublicPackageReferenceOfEveryPackableProject in tests/timewarp-state-tests/packaging/nuspec-dependency-allow-list-tests.cs reads this csproj and requires no disallowed ids, and `dev pack` makes the same check on the nupkg. The wasm nupkg already in artifacts/packages lists TimeWarp.Terminal 2.0.0-beta.10 in its nuspec. Impact: CI fails at the test stage, and the package cannot be packed or released. Fix: add "TimeWarp.Terminal" to the TimeWarp.State.DevTools.Wasm set in that allow-list. This is a deliberate new dependency, so record the reason in work.md: browser Trace output is not visible, and BannedSymbols.txt bans System.Console in favor of TimeWarp.Terminal. Recurrence: the existing allow-list test already catches this; the recorded results show no local test run. Found by reading the code and the packed nuspec; the test was not run.

## Reviewer summary

Round 2 review of task 203 at ac915283, covering the fix delta since 7d95c372. The fixes for M1 to M5 are correct, and M6 stays wontfix as a constructed trigger. The M2 fix introduced one new bug, M7. It adds TimeWarp.Terminal as a public dependency of the TimeWarp.State.DevTools.Wasm package, but that package's entry in the dependency allow-list was not updated. The allow-list test in timewarp-state-tests will therefore fail in CI, and `dev pack` will reject the package. The fix is one added line in tools/dev-cli/endpoints/nuspec-dependency-allow-list.cs.

I did not run the build, tests, audit or hooks, and I ran no targeted gate command. M7 comes from reading the allow-list, its test and the pack command, plus the nuspec inside the wasm package already in artifacts/packages, which lists TimeWarp.Terminal. I checked M1 and M2 against the decompiled OpenTelemetry 1.22.0 and TimeWarp.Terminal 2.0.0-beta.10 packages. The browser console output has not been seen in a real Blazor page. The implementer's record shows a passing build and audit and leaves the tests to CI, with no local test run recorded. That is how M7 went unnoticed.

I added a round 2 note to work.md. The restated goal still matches the task, so no misread was recorded.

## Reviewer detail

fix pass needed for open findings M7
