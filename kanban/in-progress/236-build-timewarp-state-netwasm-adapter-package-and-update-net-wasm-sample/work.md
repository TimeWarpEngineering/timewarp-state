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

## Results

TimeWarp.State.NetWasm adds scoped state signals and component-owned computed selectors to the generated client pipeline. Its order-250 behavior batches reads from the live store after the order-300 transaction exits, including rollback and cancellation. The NetWasm sample uses generated registrations and Microsoft DI. Its [Chromium run](evidence/program.png) exercises overlapping actions and verifies unmount by counting child selector evaluations. Core, Blazor and Plus are unchanged.

### How to validate

- `./bin/dev build` passed with zero warnings and zero errors.
- `dotnet pack source/timewarp-state-netwasm/timewarp-state-netwasm.csproj -c Release` passed. The net11.0-netwasm1.0 dependency group contains State, Mediator, DI abstractions and NwUi only. NetWasm.Sdk 0.18.1 remains a build tool.
- Smoke with `./samples/netwasm/run.sh` and `playwright-cli open http://127.0.0.1:8188/ --browser=chromium`. For comparison repeat with baseline and diagnostics. The validation run used the script's Release publish flags and a loopback Python server on port 18236 with separate directories per mode.
- Expect both counts at 1 after save, rejection and cancellation, with 3 whole-state and 2 property reads each. Concurrent rejection preserves the second increment. Unmount and increment leave 3 increments, 1 save and no further child selector evaluations.
- `playwright-cli run-code --filename=samples/netwasm/smoke.mjs` passed in headless Chromium for state, diagnostics and baseline. Diagnostics confirmed registration, activation, catalog and manifest. Baseline only simulates dispatch. This is a Playwright test with no Jaribu guard. No existing C# tests reference the new adapter. The walk reserves full `./bin/dev test` for CI.

- `ganda repo audit --fix` passed with 45 checks, zero failures and seven warnings after adding the missing Purpose region to the smoke script and repeating its State run. Audit advanced the shared version to 12.0.0-beta.29. Size and pack checks preceded that metadata change.

### Publish sizes

Release publish with NetWasm.Sdk 0.18.1 and NwUi.Browser 0.24.0, separate empty output directories. Bytes summed over every published file including metadata and symbols, then each file compressed independently with Node zlib Brotli quality 11. The module row is a subset of the directory total.

| Output | Baseline bytes | Baseline Brotli | State + Mediator + adapter bytes | State + Mediator + adapter Brotli |
| --- | ---: | ---: | ---: | ---: |
| Entire site | 389721 | 105273 | 899212 | 224208 |
| browser/Probe.wasm | 137418 | 44065 | 639272 | 161882 |

The complete site grew by 509491 bytes raw and 118935 bytes compressed. This includes stock DI and both TimeWarp libraries.

### Review

Round 1 (effort 2, roster general) reviewed 21e6af4a. Open: 2 bugs (M1, M2), 2 suggestions (M3, M4), 1 nit (M5). No disposition yet; a fix pass is needed. Findings are in `review/round-1/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
