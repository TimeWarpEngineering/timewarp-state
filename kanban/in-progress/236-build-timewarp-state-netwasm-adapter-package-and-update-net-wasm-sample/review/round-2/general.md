# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 21e6af4a7657ac9869c8b6a38cf021a1036855fb..b2d606923b73d607141671a8e2690a53cc9ddad4
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-netwasm/timewarp-state-netwasm.csproj:8

Violation. The new package joined the derived pack set without an allow-list entry or layout, which broke dev test and dev pack. Fixed: IsPackable is now false, so the allow-list test, PackCommand and the release set skip it. The readme gives the explicit pack command with -p:IsPackable=true and a manual publish step, and it now says package discovery still resolves NetWasm.Sdk. work.md records dev pack with seven standard packages and the adapter excluded.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-state-netwasm/state-signals.cs:30

Violation. Selectors stayed stale after Store.Reset or RemoveState. Fixed: the refresh callback now reads store.GetState<TState>(), which recreates a removed state. The sample has a Reset action, and smoke.mjs expects all four panels to return to 0 after it.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-netwasm/state-signals.cs:40

Opportunity. A failing binding could replace the action's own outcome. Fixed: Reconcile catches the exception, so the handler result, exception or cancellation is preserved. The Design region states the rule, and the diagnostics smoke step expects Rollback verified while a selector throws. The missing output when no logger is registered is tracked separately as M6.

### M4 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/236-build-timewarp-state-netwasm-adapter-package-and-update-net-wasm-sample/work.md

Opportunity. The recorded results did not cover the change and wrongly said no C# test reached the adapter. Fixed: work.md records the timewarp-state-tests run (197 passed, one skipped), dev pack and the opt-in pack with its nuspec dependencies. The sentence about C# tests is corrected. The ticked checklist item is qualified under Spec corrections: the full dev test suite is left to CI.

### M5 — Severity: nit — Status: fixed

- Location: samples/netwasm/program.cs:122

Opportunity. The headings and file regions described two signal strategies that no longer exist. Fixed: the headings read Whole-state selector and Property selectors, the Purpose and Design text and samples/overview.md match, and the screenshot was retaken.

### M6 — Severity: suggestion — Status: open

- Location: source/timewarp-state-netwasm/state-signals.cs:46

Opportunity. The M3 fix swallows binding errors silently in the documented setup. Trigger (produced): a selector or text binding throws after an action in an app that follows the adapter readme, or in samples/netwasm. AddGeneratedTimeWarpState registers no ILogger, and neither the readme snippet nor the sample adds one, so logger is null and logger?.LogError does nothing. Before the fix, NwUi rethrew the error so it surfaced. Impact: the error vanishes, and the binding is dead. In NwUi 0.24.0 Computed.Recompute clears its sources and throws before the effect tracks it, so the binding never runs again, even after the state recovers. The user sees a permanently stale value with no diagnostic. Checked with one targeted command, a temp runfile on NwUi 0.24.0 (net10.0 build), run to confirm this one suspicion: after a selector threw on an empty array, two later valid writes updated a sibling binding but not the failed one. Fix: when no logger is registered, write the exception to Console.Error, as NwUi's own ErrorHandling.Unobserved does, and keep LogError when one is. Update the readme sentence about logging to say where the error goes without a logger, and that a binding that threw stays stale until its component is rebuilt. Recurrence: have the diagnostics smoke step also assert that a browser console error containing Diagnostic binding failure appears.

## Reviewer notes

Reviewed the fix delta from ce700ee6 to b2d60692: the adapter source, csproj and readme, the NetWasm sample and smoke script, the overview, and the updated work.md record. Read the store, the generated registration, the Blazor render behavior, the nuspec allow-list test and the pack command around it.

M1 to M5 are resolved. The adapter is out of the derived pack set and has a documented opt-in pack and publish route. GetState in the refresh callback recreates removed states, and the smoke script covers reset. The catch in Reconcile preserves the action outcome, and NwUi still runs the other queued effects when one binding throws. The recorded results now cover the affected suite and both pack routes.

One new suggestion is open. With no logger registered, which is the readme's and the sample's setup, a binding error now disappears while the failed binding stays stale (M6).

The screenshot reads correctly as a page. The title and headings match the content, both selector views show zero after reset, the status line reads Store reset · Probe disposed, and the buttons and cards are laid out cleanly. The goal restatement matches the task, so there is no misread.
