# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 21e6af4a7657ac9869c8b6a38cf021a1036855fb..b2d606923b73d607141671a8e2690a53cc9ddad4
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 1 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-netwasm/timewarp-state-netwasm.csproj:8

Violation. The new package joined the derived pack set without an allow-list entry or layout, which broke dev test and dev pack. Fixed: IsPackable is now false, so the allow-list test, PackCommand and the release set skip it. The readme gives the explicit pack command with -p:IsPackable=true and a manual publish step, and it now says package discovery still resolves NetWasm.Sdk. work.md records dev pack with seven standard packages and the adapter excluded.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-netwasm/state-signals.cs:30

Violation. Selectors stayed stale after Store.Reset or RemoveState. Fixed: the refresh callback now reads store.GetState<TState>(), which recreates a removed state. The sample has a Reset action, and smoke.mjs expects all four panels to return to 0 after it.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-netwasm/state-signals.cs:40

Opportunity. A failing binding could replace the action's own outcome. Fixed: Reconcile catches the exception, so the handler result, exception or cancellation is preserved. The Design region states the rule, and the diagnostics smoke step expects Rollback verified while a selector throws. The missing output when no logger is registered is tracked separately as M6.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/236-build-timewarp-state-netwasm-adapter-package-and-update-net-wasm-sample/work.md

Opportunity. The recorded results did not cover the change and wrongly said no C# test reached the adapter. Fixed: work.md records the timewarp-state-tests run (197 passed, one skipped), dev pack and the opt-in pack with its nuspec dependencies. The sentence about C# tests is corrected. The ticked checklist item is qualified under Spec corrections: the full dev test suite is left to CI.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: samples/netwasm/program.cs:122

Opportunity. The headings and file regions described two signal strategies that no longer exist. Fixed: the headings read Whole-state selector and Property selectors, the Purpose and Design text and samples/overview.md match, and the screenshot was retaken.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-netwasm/state-signals.cs:46

Opportunity. The M3 fix swallows binding errors silently in the documented setup. Trigger (produced): a selector or text binding throws after an action in an app that follows the adapter readme, or in samples/netwasm. AddGeneratedTimeWarpState registers no ILogger, and neither the readme snippet nor the sample adds one, so logger is null and logger?.LogError does nothing. Before the fix, NwUi rethrew the error so it surfaced. Impact: the error vanishes, and the binding is dead. In NwUi 0.24.0 Computed.Recompute clears its sources and throws before the effect tracks it, so the binding never runs again, even after the state recovers. The user sees a permanently stale value with no diagnostic. Checked with one targeted command, a temp runfile on NwUi 0.24.0 (net10.0 build), run to confirm this one suspicion: after a selector threw on an empty array, two later valid writes updated a sibling binding but not the failed one. Fix: when no logger is registered, write the exception to Console.Error, as NwUi's own ErrorHandling.Unobserved does, and keep LogError when one is. Update the readme sentence about logging to say where the error goes without a logger, and that a binding that threw stays stale until its component is rebuilt. Recurrence: have the diagnostics smoke step also assert that a browser console error containing Diagnostic binding failure appears.

## Evidence

- program.png

## Reviewer summary

Round 2 needs one small fix pass: M1 to M5 are fixed, and one new suggestion (M6) is open.

The fix delta resolves the packaging break, the stale selectors after a reset, the masked dispatch outcome, the thin validation record and the wrong page labels.

M6 comes from the M3 fix. The new catch in StateSignals.Reconcile logs only when an ILogger<StateSignals> is registered. AddGeneratedTimeWarpState registers no logger, and neither the adapter readme's setup snippet nor the sample adds one. In that setup a throwing selector now produces no output at all, where NwUi would have surfaced the error. NwUi also drops a binding's dependencies when its selector throws, so that binding stays stale until the component is rebuilt. My round 1 text suggested the optional logger, so this gap follows from that advice.

I did not run a build, the test suite or an audit. I decompiled NwUi 0.24.0 and ran one targeted command to check M6: a small runfile in a temp directory, since deleted, using only the NwUi package. A selector that threw once never ran again after the state recovered, while a sibling binding kept updating. The probe used the plain .NET build of NwUi, not the browser build.

The implementer's goal restatement matches the task, so there is no misread to record. I added a session line and a round 2 status to work.md and left them unstaged.

## Reviewer detail

fix pass needed for open findings M6
