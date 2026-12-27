# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2d0cdee32001065b723abedf9fcc0c10819a1e1c..35f0477865199be9293d275c3f49353cc30b0ffc
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state-plus/features/timers/readme.md:60

Violation. The opt-out example does not compile for a consumer. Trigger (produced): copy `public sealed class ShowSessionWarning : INonActivityAction;` from the readme into an app. INonActivityAction extends IAction, and TimeWarpStateActionAnalyzer (source/timewarp-state-analyzer/timewarp-state-action-analyzer.cs, packed with TimeWarp.State) reports error TWS0001 for any concrete IAction that is not nested in an IState. Impact: the only documentation of the new opt-out fails to build, which is the same kind of readme fault this task was filed to fix. Fix: show the action nested in a state's action set, for example `public sealed partial class SessionState : State<SessionState> { public static class ShowWarningActionSet { public sealed class Action : INonActivityAction; ... } }`, and update the sentence below it that names `ShowSessionWarning`. Recurrence: TWS0001 already enforces the rule in code; readme snippets are not compiled.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-plus/features/timers/readme.md:119

Opportunity. The ActionSets example was rewritten although it was valid, and the card says to change only what it names. Trigger: the old lines `await TimerState.AddTimer("NewTimer", ...)` and `await TimerState.ResetTimersOnActivity()` call the dispatch methods that DispatchMethodEmitter generates for each nested *ActionSet of a state; the Plus project references that generator and TimerState is partial. Impact: the readme now steers readers away from the generated dispatch methods to a longer raw `sender.Send(new TimerState.AddTimerActionSet.Action(...))`. Fix: restore the two generated-method calls and the original lead-in. If useful, add that TimerState must come from the store (`Store.GetState<TimerState>()` or a component's GetState), because an injected instance has no Sender. Recurrence: none needed beyond keeping to the card's scope.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-plus/features/timers/multi-timer-post-processor.cs:5

Opportunity. The Design region lost a constraint that still holds: `Do not inject TimerState; only Store.GetState assigns Sender. Direct send matches ActiveActionBehavior and forwards the request token.` Trigger: a later edit that simplifies the processor by injecting TimerState and calling ResetTimersOnActivity(). Commit f12925d5 fixed exactly that bug: an injected TimerState is a DI transient whose Sender is never assigned. Impact: the recorded reason for the ISender dependency is gone from the file, and this card itself invites replacing the action with a direct call. Fix: put that sentence back in the Design region next to the two new lines. Dropping the duplicated opt-in and IInternalAction lines is fine. Recurrence: the Design region is the guard here.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-state-plus/features/timers/readme.md:136

Opportunity, documentation drift. The Troubleshooting line `Verify that your notification handlers are properly registered in the dependency injection container` contradicts the corrected Registering Services section, which says the generated mediator registers handlers automatically. Trigger: a reader whose timer does not fire follows this line and adds back the hand registration that RR-plus-18 removes. Fix: replace it with a check that fits generated registration, for example that the handler implements `INotificationHandler<TimerElapsedNotification>` in an assembly the host's generated mediator covers, or delete the line.

## Reviewer summary

The two timer code fixes are correct, but the readme needs a fix pass, so this round is Blocked with four open findings: one bug, two suggestions and one nit.

What holds up:
- `INonActivityAction` makes the post-processor skip the timer reset. Every other request still resets the timers.
- `TimerState` clones now keep the original synchronization context and share the running timers.
- The new tests target both faults. Each would fail if its fix were reverted.
- The goal restatement matches the task, so there is no misread to record.

What needs fixing:
- **M1 (bug):** the new readme opt-out example declares a top-level action. Our own analyzer rejects that with error TWS0001.
- **M2 (suggestion):** the readme's valid `TimerState.AddTimer(...)` examples were replaced with raw sends, which the task did not ask for.
- **M3 (suggestion):** a Design note that records an earlier real bug was deleted.
- **M4 (nit):** the readme's troubleshooting section still tells readers to check handler registration in DI.

I reviewed by reading only and ran no build, tests or audit. The implementer's record says the build passed and the audit had zero failures. It says the two changed test files compiled, not that they ran. `dev test` covers the Plus suite, so CI will be their first recorded run. I added a short review note to `## Results` in `work.md`. The final disposition still has to be written after the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
