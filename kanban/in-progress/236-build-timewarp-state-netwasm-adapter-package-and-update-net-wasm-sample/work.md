## Goal (implementer restatement)

Create an opt-in `source/timewarp-state-netwasm` adapter package beside `source/timewarp-state-blazor` so `NetWasm.UI` (`NwUi.Browser`, `net11.0-netwasm`) applications can consume `TimeWarp.State` cleanly without any Blazor dependencies or hand-wired `Engine` boilerplate.

This keeps `source/timewarp-state` completely free of `NetWasm.UI` dependencies and leaves `timewarp-state-blazor` and `TimeWarp.Architecture` untouched. Once this adapter is proven in `samples/netwasm`, it provides the foundation for a vertical-slice pilot in `TimeWarp.Architecture`.


- 235


- **Blocker before implementation starts:** Also waits for `timewarp-mediator` task 090 (closed DI activation factories in `AddGeneratedMediator`) to merge, release, and be pinned in `Directory.Packages.props` so `samples/netwasm` can use `AddGeneratedMediator<ClientPipeline>()` with stock `Microsoft.Extensions.DependencyInjection` instead of a manual `Engine` provider.
- Create a new isolated package project `source/timewarp-state-netwasm/timewarp-state-netwasm.csproj` beside `source/timewarp-state-blazor`, targeting `net11.0-netwasm` (using `NetWasm.Sdk` or referencing `NwUi` cleanly while keeping the repo's main solution build and existing Blazor packages unaffected — document clearly how it fits into the build/pack flow).
- Keep all `NetWasm` / `NwUi` dependencies strictly inside `timewarp-state-netwasm` (never in `timewarp-state` core or `timewarp-state-blazor`).
- Implement the reactive signal bridge:
  - An outer Mediator pipeline behavior (ordered outside `StateTransactionBehavior`) that reconciles the live state after every action settles — including rollback on exception and cancellation — inside a single `Scheduler.Batch(...)`. (Never publish from `Store.Commit`, which installs the clone before handler mutation.)
  - A clean component-facing read API backed by NetWasm.UI signals (`Signal<TState>` + per-property `Computed<TProp>` selectors, or generated per-property signal projections) so components only re-evaluate bindings whose selected values actually changed.
  - Proper scope and component disposal so unmounted components release subscriptions without leaks.
  - An explicit reflection-free registration extension (e.g., `AddTimeWarpStateNetWasm(...)`) that composes cleanly with task 235's reflection-free State registration and `AddGeneratedMediator<ClientPipeline>()`.
- Update `samples/netwasm`:
  - Replace the manual `Engine` and `Scheduler.Batch` glue in `bridge.cs` / `program.cs` with `timewarp-state-netwasm`, `timewarp-state`, and `AddGeneratedMediator<ClientPipeline>()`.
  - Exercise increment, async save, rollback on exception, cancellation, concurrent dispatch, and component disposal in headless Chromium.
  - Measure and record both uncompressed and Brotli-compressed publish sizes (baseline vs. `TimeWarp.State` + `TimeWarp.Mediator` + `timewarp-state-netwasm`) in `work.md`.
- Keep the NetWasm toolchain (`NetWasm.Sdk`) out of the packed NuGet dependencies of `timewarp-state-netwasm` (respecting the NetWasm Community License 1.0 boundary).
- Do not break any existing `timewarp-state`, `timewarp-state-blazor`, or `timewarp-state-plus` APIs or tests.


- Verify `timewarp-mediator` task 090 release is pinned in `Directory.Packages.props`
- Create `source/timewarp-state-netwasm` package beside `source/timewarp-state-blazor` with zero NetWasm dependencies leaked into `timewarp-state` core
- Implement outer transaction-settling signal-sync pipeline behavior using `Scheduler.Batch(...)` (covering commit, rollback on exception, cancellation, and concurrent actions)
- Implement the component-facing reactive read API (state signal + per-property `Computed<T>` selectors or generated signal wrappers) and scope/component disposal
- Implement reflection-free `AddTimeWarpStateNetWasm(...)` registration composing with task 235 and `AddGeneratedMediator<ClientPipeline>()`
- Update `samples/netwasm` to consume `timewarp-state-netwasm` and `AddGeneratedMediator<ClientPipeline>()`, removing the manual `Engine` and `Dashboard.Run` signal-sync glue
- Verify in Playwright headless Chromium: increment, async save, rollback on exception, cancellation, concurrent dispatch, and disposal
- Record uncompressed and Brotli-compressed publish sizes (baseline vs. State + adapter) in `work.md`
- Run `./bin/dev build` and `./bin/dev test` and confirm zero regressions

## Session

- Implementer Codex, 2026-12-31. Mediator PR #185 merged and v15.0.0-beta.14 released. Both package pins match.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-31T13:23:20Z
- Review round 1, general axis, effort 2, Claude Opus 5.6, 2026-12-31.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a0ababda-ceeb-4ce4-94ab-a30067862254, max-turns 120, artifacts verdict.json — 2026-12-31T13:26:20Z

- Codex fix pass, 2026-12-31. Addressed round 1 findings M1–M5.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-31T13:33:28Z
- Review round 2, general axis, effort 2, Claude Opus 5.6, 2026-12-31.
- Codex fix pass, 2026-12-31. M6 requires a console diagnostic when the sample runs without a logger.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-31T13:40:41Z
- Review round 3, general axis, effort 1, Claude Opus 5.6, 2026-12-31.

## Spec corrections

- “Run `./bin/dev build` and `./bin/dev test` and confirm zero regressions” uses the affected Fixie suite locally because this CLI has no test file parameter and the walk reserves the full suite for CI. The tick records local validation only.

## Results

TimeWarp.State.NetWasm adds scoped state signals and component-owned computed selectors to the generated client pipeline. Its order-250 behavior batches reads from the live store after the order-300 transaction exits, including rollback and cancellation. The NetWasm sample uses generated registrations and Microsoft DI. Its [Chromium run](evidence/program.png) exercises overlapping actions and verifies unmount by counting child selector evaluations. Reset recreates observed states, and a failing binding reports its exception through the registered logger or the browser console while preserving the action outcome. Packaging is opt-in. Core, Blazor and Plus are unchanged.

### How to validate

- `./bin/dev build` passed with zero warnings and zero errors.
- `dotnet tool restore` restored the local Fixie runner. `dotnet tool run fixie -- timewarp-state-tests --configuration Release --no-build` passed 197 tests, with one SkipExample skipped. The nuspec dependency allow-list test scans source projects and ran in this suite. It has no standalone Jaribu guard.
- `dotnet pack source/timewarp-state-netwasm/timewarp-state-netwasm.csproj -c Release -p:IsPackable=true` passed after moving a comment to Design. The nuspec lists State, Mediator, DI and Logging abstractions and NwUi. NetWasm.Sdk is absent. Inspect the package before standard pack clears the output directory.
- `./bin/dev pack` verified seven standard packages and passed six layout tests. The adapter is excluded.
- Smoke with `./samples/netwasm/run.sh` and `playwright-cli open http://127.0.0.1:8188/ --browser=chromium`. Repeat with baseline and diagnostics. The run used the script's Release publish flags and a loopback Python server on port 19236 with separate directories per mode.
- `playwright-cli run-code --filename=samples/netwasm/smoke.mjs` passed in headless Chromium for State, diagnostics and baseline. Baseline simulates dispatch.
- Expect counts of 1 and 1 after save, rejection and cancellation. Concurrent rejection preserves the second increment. Unmount and increment leave 3 increments, 1 save and no further child selector evaluations. Reset returns both views to zero. Diagnostics must also show rollback and a browser console error containing `Diagnostic binding failure`. The M6 run on port 19237 passed in State (no errors) and diagnostics (exactly that error).
- `ganda repo audit --fix` passed with 45 checks, zero failures and seven warnings.

### Publish sizes

Release publish with NetWasm.Sdk 0.18.1 and NwUi.Browser 0.24.0, separate empty output directories. Bytes summed over every published file including metadata and symbols, then each file compressed independently with Node zlib Brotli quality 11. The module row is a subset of the directory total.

| Output | Baseline bytes | Baseline Brotli | State + Mediator + adapter bytes | State + Mediator + adapter Brotli |
| --- | ---: | ---: | ---: | ---: |
| Entire site | 390160 | 105254 | 921282 | 225076 |
| browser/Probe.wasm | 137857 | 44051 | 660992 | 162701 |

The complete site grew by 531122 bytes raw and 119822 bytes compressed. This includes stock DI and both TimeWarp libraries.

### Review

Round 1 (effort 2, roster general) reviewed 21e6af4a. Open: 2 bugs (M1, M2), 2 suggestions (M3, M4), 1 nit (M5). The fix pass isolates pack discovery, refreshes removed states, logs binding failures through an optional logger, validates packaging and corrects selector labels. Findings are in `review/round-1/`.

Round 2 (effort 2, roster general) reviewed b2d60692. M1 to M5 are fixed. M6 addressed. The sample publish rejected System.Console (RS0030), so the fallback uses NetWasm JSImport to call globalThis.console.error directly. Both Release publishes passed after the change. The readme explains that a failed binding stays stale until its component is rebuilt. Findings are in `review/round-2/`.

Round 3 (effort 1, roster general) reviewed 4d573fbf. M6 is fixed and there are no new findings. Final counts: 2 bugs, 3 suggestions and 1 nit, all fixed, 0 open, 0 wontfix. Disposition: clean. The result is in `review/round-3/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Blocked — open M6
- Round 3: Done
