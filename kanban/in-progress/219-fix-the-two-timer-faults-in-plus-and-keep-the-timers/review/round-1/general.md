# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2d0cdee32001065b723abedf9fcc0c10819a1e1c..35f0477865199be9293d275c3f49353cc30b0ffc
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-state-plus/features/timers/readme.md:60

Violation. The opt-out example does not compile for a consumer. Trigger (produced): copy `public sealed class ShowSessionWarning : INonActivityAction;` from the readme into an app. INonActivityAction extends IAction, and TimeWarpStateActionAnalyzer (source/timewarp-state-analyzer/timewarp-state-action-analyzer.cs, packed with TimeWarp.State) reports error TWS0001 for any concrete IAction that is not nested in an IState. Impact: the only documentation of the new opt-out fails to build, which is the same kind of readme fault this task was filed to fix. Fix: show the action nested in a state's action set, for example `public sealed partial class SessionState : State<SessionState> { public static class ShowWarningActionSet { public sealed class Action : INonActivityAction; ... } }`, and update the sentence below it that names `ShowSessionWarning`. Recurrence: TWS0001 already enforces the rule in code; readme snippets are not compiled.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-state-plus/features/timers/readme.md:119

Opportunity. The ActionSets example was rewritten although it was valid, and the card says to change only what it names. Trigger: the old lines `await TimerState.AddTimer("NewTimer", ...)` and `await TimerState.ResetTimersOnActivity()` call the dispatch methods that DispatchMethodEmitter generates for each nested *ActionSet of a state; the Plus project references that generator and TimerState is partial. Impact: the readme now steers readers away from the generated dispatch methods to a longer raw `sender.Send(new TimerState.AddTimerActionSet.Action(...))`. Fix: restore the two generated-method calls and the original lead-in. If useful, add that TimerState must come from the store (`Store.GetState<TimerState>()` or a component's GetState), because an injected instance has no Sender. Recurrence: none needed beyond keeping to the card's scope.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-state-plus/features/timers/multi-timer-post-processor.cs:5

Opportunity. The Design region lost a constraint that still holds: `Do not inject TimerState; only Store.GetState assigns Sender. Direct send matches ActiveActionBehavior and forwards the request token.` Trigger: a later edit that simplifies the processor by injecting TimerState and calling ResetTimersOnActivity(). Commit f12925d5 fixed exactly that bug: an injected TimerState is a DI transient whose Sender is never assigned. Impact: the recorded reason for the ISender dependency is gone from the file, and this card itself invites replacing the action with a direct call. Fix: put that sentence back in the Design region next to the two new lines. Dropping the duplicated opt-in and IInternalAction lines is fine. Recurrence: the Design region is the guard here.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-state-plus/features/timers/readme.md:136

Opportunity, documentation drift. The Troubleshooting line `Verify that your notification handlers are properly registered in the dependency injection container` contradicts the corrected Registering Services section, which says the generated mediator registers handlers automatically. Trigger: a reader whose timer does not fire follows this line and adds back the hand registration that RR-plus-18 removes. Fix: replace it with a check that fits generated registration, for example that the handler implements `INotificationHandler<TimerElapsedNotification>` in an assembly the host's generated mediator covers, or delete the line.

## Reviewer notes

Reviewed the full diff against master, the timers feature, the State base class, the action analyzer, the dispatch method generator, the action tracking behavior, the test runner entry point and the recorded results.

RR-plus-09: SkipReset is cached per closed generic and covers IInternalAction and INonActivityAction, and all other requests still reset. Unlike an internal action, an opted-out action can still be tracked by ActiveActionBehavior, as the new Design region says. The reset stays an action, and the Notes give a sound reason, which the task allows.

RR-plus-10: the private copy constructor carries over the logger, publisher, options, synchronization context and the shared Timers dictionary. StateTransactionBehavior still assigns Sender to the clone, and the public constructor is unchanged. The Design region now states the clone rule.

Tests: the warning test uses the readme's two timers and a handler that sends an opted-out action, and a reset would add a second sent item and fail it. The clone test clears the current context before cloning and expects the post to go to the first context. The record says these tests compiled, not that they ran; dev test covers the Plus suite, so CI runs them.

Readme: the ValueTask return, the removed hand registration and the one-shot restart are correct. The opt-out example breaks TWS0001 (M1), the ActionSets example was changed without need (M2), and one troubleshooting line is stale (M4). The processor's Design region lost a constraint that still holds (M3).

The goal restatement matches the task. No public API was removed. No targeted command was needed. Conclusion: the code is sound, and a small fix pass on the readme and one Design region is needed.
