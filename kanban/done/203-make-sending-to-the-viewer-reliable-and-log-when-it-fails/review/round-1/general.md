# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d279730fc139d26b0f5113991c281af6e9d9abdb..7d95c372f83a0acc76526a54dbe30bba25a48fe8
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-state-devtools-export/dev-tools-span-exporter.cs:147

Violation. A normal shutdown can log a failure warning, but the task says a normal shutdown logs nothing. The Disposed flag is set only in Dispose. In OpenTelemetry 1.22.0, TracerProviderSdk.Dispose calls Processor.Shutdown(5000) first, and BatchExportProcessor.OnShutdown waits for the worker to drain the queue before it calls exporter.Shutdown and later Dispose. The last batch is therefore posted while Disposed is still false. Trigger (produced): stopping the Aspire AppHost stops the viewer and the app together, with spans still queued from the last 200 ms; the final post is refused and, if no outage was already reported, a warning is logged. Impact: a false failure report on ordinary stops. Fix: mark the exporter as stopping before the drain starts, for example with a small BatchActivityExportProcessor subclass whose OnShutdown sets the flag and then calls base.OnShutdown. Keep attempting the last posts, but skip IngestLog while stopping. Recurrence: a test that queues a span, shuts the provider down against a closed port, and expects no warning. Found by reading the decompiled package; not reproduced.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-state-devtools-wasm/dev-tools-wasm-exporter.cs:62

Violation. The browser exporter's failure and recovery messages are not visible, so RR-channel-12 is not met for that sender. IngestLog is built without a logger and falls back to Trace. In browser-wasm the default trace listener goes to Debugger.Log, whose JavaScript hook forwards only when INTERNAL.logging.debugger is set, and the runtime leaves INTERNAL.logging undefined. Trigger (produced): any web-spa Development session with the viewer down. Impact: failed or refused browser posts stay as silent as before, while the readme says Trace reports them. Targeted check, run because this decides whether the requirement is met: a throwaway browser-wasm console app on 11.0.1, published in Debug and run under Node with debug levels 0 and -1, printed its Console.Error line and not its Trace.TraceWarning line. It was not run in a real Blazor page. Fix: give the browser sender an output that reaches the console, such as Console.Error for the failure and Console.WriteLine for the recovery, or pass it the host's ILogger. Update the ingest-log.cs Design region and the wasm readme to match. Recurrence: a test on the wasm exporter with a failing handler that asserts one failure and one recovery on the chosen output.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-state-devtools-export/dev-tools-manifest-publisher.cs:61

Opportunity. The retry window is only about two seconds in the case the finding describes. When the viewer is not yet listening, a loopback connection is normally refused at once, so five attempts cover just the four half-second gaps. The roughly twelve seconds in the Design region applies only when every attempt times out. Trigger (produced): the viewer takes more than about two seconds longer than the app to start listening. A search of the timewarp-dev-tools source found no health check on the viewer resource, so WaitFor in timewarp-architecture does not wait for it to listen. Impact: the manifest is lost until the app restarts, which is the original RR-channel-04 symptom. Fix: bound the retry by elapsed time instead of attempt count, for example retry every half second until about 15 seconds have passed, and correct the Design region and readme. Recurrence: a test that opens the listener about three seconds after StartAsync and expects the manifest to arrive.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-state-devtools-export/timewarp-state-dev-tools-export.cs:25

Violation. The comment now reads 'serviceProvider or assemblies is null.', but the method that throws takes serviceCollection and assemblies. It looks like a rename that caught the wrong word. Trigger: reading the Design region of AddTimeWarpStateDevToolsManifest. Impact: the comment names a parameter the method does not have. Fix: change it to 'serviceCollection or assemblies is null.'

### M5 — Severity: nit — Status: open

- Location: source/timewarp-state-devtools-wasm/dev-tools-wasm-exporter.cs:10

Violation. The edited Design sentence says 'Shutdown is silent, so a stopped inspector cannot throw into the app.' The reason no longer fits: a stopped inspector cannot throw because every network and HTTP failure is caught, not because shutdown is silent. Trigger: reading the Design region. Impact: the recorded reason for the catch is lost. Fix: state both facts separately, for example 'Every network and HTTP failure is caught, so a stopped inspector cannot throw into the app. The first failure and the recovery are logged. Shutdown logs nothing.' Wrap the line like its neighbours.

### M6 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-devtools-export/dev-tools-span-exporter.cs:122

Violation, constructed. A span too large to send sets the same Failed flag as an unreachable viewer, so the next successful post logs 'recovered' and the next oversized span warns again. Trigger (constructed): repeated spans over 1 MiB. MaxSnapshotChars defaults to 16,384, and no override turned up in this repo's source and samples or in timewarp-architecture, timewarp-dev-tools, timewarp-amina and timewarp-financial. Impact: repeated warning and recovery pairs while the viewer is healthy. Fix if it ever matters: report an oversized span once, separately from the outage flag. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the full product diff, the callers in this repo, the consuming AppHost wiring in timewarp-architecture, the viewer's ingest limits in timewarp-dev-tools, and the OpenTelemetry 1.22.0 batch processor shutdown path. The restated goal matches the task.

What holds up: SpanBatches counts encoded bytes including the comma and the closing characters, flushes before an oversized span, and keeps its neighbours. The 1 MiB constant equals the viewer's own limit and is public for it to use. The manifest publisher runs as a BackgroundService, stops on success or host stop, and does not log its own cancellation. Both server senders open SuppressInstrumentationScope around their posts. The host logger is resolved when one is registered.

What does not: the span exporter can warn during a normal shutdown (M1), and the browser exporter's messages do not reach the console (M2). The manifest retry window is about two seconds when connections are refused (M3). Two comments are wrong or misleading (M4, M5). One constructed case is recorded and not blocking (M6).

Test record: the build and audit are recorded as passing, and the Fixie suite is left to CI, with no local test run recorded. New tests cover the byte boundary, an oversized span, retry, warning suppression and recovery. No test covers a silent shutdown of the span exporter or visible browser logging, which are the two bugs above.
