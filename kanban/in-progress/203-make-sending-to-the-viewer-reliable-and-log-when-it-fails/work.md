## Session

- Implementing task 203 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:29:28Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 5e841e5f-9657-4ea5-a1be-364f23bde1b2, max-turns 120, artifacts verdict.json — 2026-12-26T23:34:58Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T23:40:26Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T23:48:02Z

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
- Round 2: Blocked — open M7
- Round 3: Done
## Notes

The three HTTP senders still matched the findings. The snapshot recorder skips local snapshots and does not send requests. The viewer endpoint and the timewarp-architecture resource health check are outside this repository. The public limit on IngestSchema is available to the viewer. Both exporters here compile the same batching code.

The round 1 fix pass addresses M1 through M5. The processor silences diagnostics before the OpenTelemetry worker drains its queue. The browser uses TimeWarp.Terminal to reach the console without direct System.Console calls. A deadline keeps fast connection refusals from exhausting the manifest retries in two seconds. Both Design comments match the code.

The round 2 fix for M7 allows TimeWarp.Terminal as a public dependency of TimeWarp.State.DevTools.Wasm. Browser Trace output is invisible, and BannedSymbols.txt bans direct System.Console calls in favor of TimeWarp.Terminal.

## Results

The manifest publisher starts in the background and retries for up to 15 seconds with a half-second gap and a two-second request timeout. Server posts suppress OpenTelemetry instrumentation. Both span exporters split encoded JSON at 1 MiB and skip only a span that cannot fit alone. Each sender reports the first failure and recovery and stays quiet on shutdown. Server registrations use host logging when available. Standalone server senders use Trace. The browser writes failures to standard error and recoveries to standard output. The Wasm package allow-list includes TimeWarp.Terminal for those messages.

### How to validate

- `./bin/dev build` passed with zero warnings and errors on the M7 fix.
- `tests/timewarp-state-devtools-tests/ingest-schema-tests.cs` covers encoded size boundaries, oversized spans, retries, recovery and a listener that starts three seconds late. Fixie, no `#if !JARIBU_MULTI` guard. CI runs it.
- `tests/timewarp-state-devtools-tests/span-exporter-tests.cs` covers provider shutdown with a queued span and closed port. Fixie, no `#if !JARIBU_MULTI` guard. CI runs it.
- `tests/timewarp-state-devtools-tests/wasm-exporter-tests.cs` checks one console failure and one recovery across repeated refusals. Fixie, no `#if !JARIBU_MULTI` guard. CI runs it.
- `tests/timewarp-state-tests/packaging/nuspec-dependency-allow-list-tests.cs` is a Fixie suite without a standalone runfile guard. `NUGET_PACKAGES="$PWD/artifacts/nuget-packages" dotnet fixie timewarp-state-tests --tests 'TimeWarp.State.Packaging.NuspecDependencyAllowList_Should_.*'` passed all six tests, including the public package reference check.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failed and 4 warnings.
- Smoke — Start the inspected app before the viewer, bring up the viewer after three seconds and send a batch with two 600 KiB snapshots from each runtime. Stop the host during a retry.
- Expect — Startup proceeds immediately. The manifest arrives after retry, with one warning and one recovery per affected sender. Both snapshots arrive in separate requests. The app trace omits server ingest requests and stopping produces no warning even when the viewer closes before the final batch drains.

### Review

- Round 1 (effort 2, roster `general`), reviewed at 7d95c372: 2 bugs, 1 suggestion and 2 nits open, 1 nit wontfix (constructed trigger). No disposition yet. A fix pass is needed for M1, M2, M3, M4 and M5.
- The restated goal matches the task. No misread recorded.
- Round 2 (effort 2, roster `general`), reviewed the fix delta 7d95c372..ac915283: M1 to M5 fixed, M6 still wontfix, 1 new bug open. No disposition yet. A fix pass is needed for M7: `TimeWarp.Terminal` is missing from the `TimeWarp.State.DevTools.Wasm` entry in `tools/dev-cli/endpoints/nuspec-dependency-allow-list.cs`.
- Round 3 (effort 1, roster `general`), reviewed the fix delta ac915283..c204d17d: M7 fixed, no new findings.
- Final counts: bug 3 fixed, suggestion 1 fixed, nit 2 fixed and 1 wontfix, 0 open.
- Disposition: `accepted-exceptions`. M6 stays wontfix because its trigger is constructed: it needs repeated spans over 1 MiB, and round 1 found no override of the 16,384 character snapshot limit in the org repos it searched.
- Files: `review/review-framework.md`, and `merged.md` and `verdict.json` under `review/round-1/`, `review/round-2/` and `review/round-3/`.
