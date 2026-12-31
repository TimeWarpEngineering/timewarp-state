# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 4c72533c5aa13f53fd4842d00fcd1c779bf39d79..21e6af4a7657ac9869c8b6a38cf021a1036855fb
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state-netwasm/timewarp-state-netwasm.csproj:8

Violation. The new package breaks the repo's test and pack flow. Trigger (produced): any `dev test`, `dev pack`, PR CI run or release on this branch. PackableProjectService scans every csproj under source/, and the targeted command `dotnet msbuild source/timewarp-state-netwasm/timewarp-state-netwasm.csproj -getProperty:IsPackable,PackageId` (run to confirm this one suspicion) returns IsPackable true, PackageId TimeWarp.State.NetWasm. Three things then fail, from reading the code: (1) NuspecDependencyAllowList_Should_.AllowEachPublicPackageReferenceOfEveryPackableProject scans the same folder and gets `<no allow-list for TimeWarp.State.NetWasm>`; (2) PackCommand rejects the nupkg for the same reason; (3) PackageFiles.AssertLayout throws `no expected layout` for the id and also hard-codes lib/net11.0, while this package uses lib/net11.0-netwasm1.0. verify-samples runs PackCommand, so the PR pipeline fails. It also contradicts source/timewarp-state-netwasm/readme.md:3, which says the normal package build does not require the NetWasm SDK. Fix: choose one route and document it. Route A, keep it opt-in: set IsPackable to false in the csproj, document an explicit pack command that overrides it, and state how the package gets published. The packable scan still evaluates this csproj, so it still resolves NetWasm.Sdk. Either avoid that evaluation or correct the readme sentence. Route B, ship it with the others: add the allow-list entry (TimeWarp.State, TimeWarp.Mediator, Microsoft.Extensions.DependencyInjection.Abstractions, NwUi) and a netwasm layout case, and correct the readme to say pack and CI need the SDK. Recurrence: the existing allow-list test already catches this once it is run.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state-netwasm/state-signals.cs:29

Violation. Selectors stay stale after an action resets the store or removes an observed state. Trigger: an action whose handler calls Store.Reset() or RemoveState<TState>(). The org already uses this pattern in tests/test-app/test-app-client/features/application/application-state/application-state.reset-store.cs:27. After the handler, FindState returns null, the refresh callback returns early, and the backing signal keeps the removed (and possibly disposed) instance. Actions on other states do not repair it; only a later action on that same state does. Impact: the UI shows pre-reset values, which breaks the task's requirement to reconcile the live state after every action settles. The Blazor adapter does not have this gap, because a re-render calls GetState and recreates the state. Fix: in the refresh callback read `store.GetState<TState>()`, which recreates the initial state, instead of returning on null. Dispose already clears Refresh, so a disposed scope is not touched. Recurrence: add a Reset action to the sample and a reset step to samples/netwasm/smoke.mjs that expects both counts to return to 0.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-netwasm/signal-sync-behavior.cs:32

Opportunity. A failing UI binding can replace the action's own outcome. Reconcile runs in a finally block, and Scheduler.Batch flushes effects synchronously. In NwUi 0.24.0, Flush ends with ErrorHandling.ThrowPending, which rethrows a binding error that no ErrorBoundary or App.OnError handled. Trigger: a selector or text binding that throws after an action, for example indexing a list the action emptied. Impact: a committed action faults its Send, and on the failure path the binding error hides the handler exception or the OperationCanceledException that callers rely on. The Blazor equivalent, RenderSubscriptionsPostProcessor, catches and logs render errors so they never change the action result. Fix: catch exceptions from Reconcile in the behavior and log them through an optional ILogger, as the Blazor behavior does, or record in the Design region why a binding error should fault the dispatch. Recurrence: a smoke step with a throwing selector that still expects the original action status.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/236-build-timewarp-state-netwasm-adapter-package-and-update-net-wasm-sample/work.md

Opportunity. The recorded results do not cover the change and contain a wrong claim. `### How to validate` says no existing C# tests reference the new adapter and leaves `./bin/dev test` to CI. NuspecDependencyAllowList_Should_ in tests/timewarp-state-tests/packaging scans every source csproj, so it does cover the adapter and fails on it (M1). The last checklist item in task.md (build and test, zero regressions) is still unticked, and only a direct `dotnet pack` was recorded, not `dev pack`. Impact: the record reads as safe while the PR pipeline would fail. Fix: after M1, run and record the timewarp-state-tests suite and `./bin/dev pack` (or the documented opt-in pack command if the package leaves the derived set), correct the sentence about C# tests, and update the checklist item to match what was run.

### M5 — Severity: nit — Status: open

- Axis: general
- Location: samples/netwasm/program.cs:104

Opportunity. The page headings no longer describe the sample. `One signal per state` and `One signal per property` were true when Dashboard held separate signals. Both sections now read the same single backing signal through Computed selectors: the first selects the whole state, the second selects one property. The adapter readme says each observed state has one backing signal, so the second heading contradicts it. The file's Purpose and Design text (`two signal strategies`, `Publish both views after the pipeline settles`) is stale for the same reason, as is samples/overview.md:73 (`whole-state and property signals`). Fix: rename the headings to something like `Whole-state selector` and `Property selectors`, and update the Purpose and Design text and the overview sentence. Retake evidence/program.png after the rename.

## Evidence

- program.png

## Reviewer summary

Round 1 needs a fix pass: 2 bugs, 2 suggestions and 1 nit are open.

The adapter's core design holds up. The order-250 behavior wraps the order-300 transaction and refreshes signals after commit, rollback and cancellation. Component-owned Computed selectors dispose on unmount. The nuspec carries no NetWasm.Sdk dependency.

The main problem is packaging. The new csproj sits under source/ with IsPackable=true, so `dev pack` picks it up. It has no entry in the nuspec allow-list and no layout in the packaging tests. From reading the code, one existing unit test in `dev test` fails, and `dev pack` (run by the verify-samples stage of PR CI) fails too. The adapter readme says the normal package build is unaffected, which is not true.

The second bug is that a selector keeps showing the old value after an action resets the store or removes the state.

I did not run a build, tests or an audit. I ran one targeted command, `dotnet msbuild source/timewarp-state-netwasm/timewarp-state-netwasm.csproj -getProperty:IsPackable,PackageId`, to confirm the project joins the derived pack set. It returned IsPackable true and PackageId TimeWarp.State.NetWasm. I also decompiled NwUi 0.24.0 to check signal, batch and error behavior.

The implementer's goal restatement copies the task, so there is no misread to record. I added a session line and a review status to work.md and left them unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
