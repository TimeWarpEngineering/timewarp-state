## Session

- Implementing task 203 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:29:28Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 5e841e5f-9657-4ea5-a1be-364f23bde1b2, max-turns 120, artifacts verdict.json — 2026-12-26T23:34:58Z

## Goal (implementer restatement)

Make sending to the viewer reliable, and log when it fails
- **RR-channel-04:** The one-time manifest post can be sent before the inspector is listening, and is then lost.
- **RR-channel-05:** The server exporter's own posts show up in the app's traces.
- **RR-channel-07:** Constructed: one large batch is dropped whole.
- **RR-channel-12:** Log when the inspector cannot be reached or refuses data.
- Retry the manifest in the background for a short, limited time. Startup then no longer waits for it.
- Wrap each server export in `SuppressInstrumentationScope`.
- Split a batch by size before sending, and keep the byte limit beside `IngestSchema`. Task 048 in `timewarp-dev-tools` asks for this too.
- Log the first failure with its status or exception, then stay quiet until sending works again. A normal shutdown logs nothing.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.
- Log the recovery after a failed or refused post. Keep the two-second limit.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5

## Notes

The three HTTP senders still matched the findings. The snapshot recorder skips local snapshots and does not send requests. The viewer endpoint and the timewarp-architecture resource health check are outside this repository. The public limit on IngestSchema is available to the viewer. Both exporters here compile the same batching code.

## Results

The manifest publisher starts in the background and makes up to five attempts with a half-second gap and a two-second request timeout. Server posts suppress OpenTelemetry instrumentation. Both span exporters split encoded JSON at 1 MiB and skip only a span that cannot fit alone. Each sender reports the first failure and recovery and stays quiet on shutdown. Server registrations use host logging when available. The browser and standalone senders use Trace.

### How to validate

- `./bin/dev build` passed with zero warnings and errors after correcting identifier and comment diagnostics.
- `tests/timewarp-state-devtools-tests/ingest-schema-tests.cs` is a Fixie suite without a `#if !JARIBU_MULTI` guard. CI runs it. Added exact byte boundary, oversized span, retry, warning suppression and recovery coverage.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failed and 4 warnings.
- Smoke — Start the inspected app before the viewer, bring up the viewer within two seconds and send a batch with two 600 KiB snapshots from each runtime. Stop the host during a retry.
- Expect — Startup proceeds immediately. The manifest arrives after retry, with one warning and one recovery per affected sender. Both snapshots arrive in separate requests. The app trace omits server ingest requests and stopping produces no cancellation warning.

### Review

- Round 1 (effort 2, roster `general`), reviewed at 7d95c372: 2 bugs, 1 suggestion and 2 nits open, 1 nit wontfix (constructed trigger). No disposition yet. A fix pass is needed for M1, M2, M3, M4 and M5.
- The restated goal matches the task. No misread recorded.
