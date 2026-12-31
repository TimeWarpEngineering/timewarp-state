# Build timewarp-state-netwasm adapter package and update NetWasm sample

## Description

Create an opt-in `source/timewarp-state-netwasm` adapter package beside `source/timewarp-state-blazor` so `NetWasm.UI` (`NwUi.Browser`, `net11.0-netwasm`) applications can consume `TimeWarp.State` cleanly without any Blazor dependencies or hand-wired `Engine` boilerplate.

This keeps `source/timewarp-state` completely free of `NetWasm.UI` dependencies and leaves `timewarp-state-blazor` and `TimeWarp.Architecture` untouched. Once this adapter is proven in `samples/netwasm`, it provides the foundation for a vertical-slice pilot in `TimeWarp.Architecture`.

## Depends on

- 235

## Requirements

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

## Checklist

- [x] Verify `timewarp-mediator` task 090 release is pinned in `Directory.Packages.props`
- [x] Create `source/timewarp-state-netwasm` package beside `source/timewarp-state-blazor` with zero NetWasm dependencies leaked into `timewarp-state` core
- [x] Implement outer transaction-settling signal-sync pipeline behavior using `Scheduler.Batch(...)` (covering commit, rollback on exception, cancellation, and concurrent actions)
- [x] Implement the component-facing reactive read API (state signal + per-property `Computed<T>` selectors or generated signal wrappers) and scope/component disposal
- [x] Implement reflection-free `AddTimeWarpStateNetWasm(...)` registration composing with task 235 and `AddGeneratedMediator<ClientPipeline>()`
- [x] Update `samples/netwasm` to consume `timewarp-state-netwasm` and `AddGeneratedMediator<ClientPipeline>()`, removing the manual `Engine` and `Dashboard.Run` signal-sync glue
- [x] Verify in Playwright headless Chromium: increment, async save, rollback on exception, cancellation, concurrent dispatch, and disposal
- [x] Record uncompressed and Brotli-compressed publish sizes (baseline vs. State + adapter) in `work.md`
- [ ] Run `./bin/dev build` and `./bin/dev test` and confirm zero regressions

## Session

- Created: 2318242 (2026-12-31)

## Notes

- Follow-up to tasks 188, 234, and 235.
- Cross-repo prerequisite: `timewarp-mediator` task 090 (closed DI activation factories).
- Keep `NetWasm.Sdk` and `NwUi.Browser` pins aligned with the versions verified in task 234 (`0.18.1` / `0.24.0`, or newer if tested cleanly).
