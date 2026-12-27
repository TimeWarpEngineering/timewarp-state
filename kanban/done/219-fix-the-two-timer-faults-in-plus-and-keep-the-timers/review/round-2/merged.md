# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 35f0477865199be9293d275c3f49353cc30b0ffc..d4040b13c5d7a629008de91a8b05ca5254d63744
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/timers/readme.md:60

Violation. The opt-out example declared a top-level INonActivityAction, which analyzer rule TWS0001 rejects as an error in a consumer app. Fixed in 5801c7dc: the action is nested in SessionState.ShowWarningActionSet with a StateActionHandler that returns ValueTask, and the sentence below it names SessionState.ShowWarningActionSet.Action. The shape matches the State base class, the handler base class and the analyzer rules, and work.md records a compile with the analyzer and no diagnostics.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/timers/readme.md:140

Opportunity. The valid generated-method examples had been replaced with raw sender.Send calls. Fixed in 5801c7dc: the original lead-in and the TimerState.AddTimer and TimerState.ResetTimersOnActivity calls are restored, and the example now gets TimerState from Store.GetState<TimerState>(), which assigns Sender.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/timers/multi-timer-post-processor.cs:8

Opportunity. The Design region had lost the constraint against injecting TimerState. Fixed in 5801c7dc: the region again says not to inject TimerState, that only Store.GetState assigns Sender, and that the direct send matches ActiveActionBehavior and forwards the request token.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/timers/readme.md:158

Opportunity, documentation drift. The troubleshooting line told readers to check handler registration in the DI container, which contradicted generated registration. Fixed in 5801c7dc: it now says to check that the handler implements INotificationHandler<TimerElapsedNotification> in an assembly covered by the host's generated mediator.

## Reviewer summary

All four round 1 findings are fixed, and I found nothing new in the fix commit (5801c7dc). The review is Done with a clean disposition.

- **M1 (bug):** the readme's opt-out example now nests the action inside a `SessionState` action set, so analyzer rule TWS0001 no longer rejects it.
- **M2 (suggestion):** the generated `TimerState.AddTimer(...)` and `ResetTimersOnActivity()` calls are back. The example now also gets `TimerState` from the store.
- **M3 (suggestion):** the note against injecting `TimerState` is back in the post-processor's Design region.
- **M4 (nit):** the troubleshooting line now points to handlers found by the generated mediator, not to hand registration.

The fix commit changed only the readme, one comment region and `work.md`, so the timer code and tests are as reviewed in round 1.

I reviewed by reading only and ran no build, tests or audit. The implementer's record says the build passed with zero warnings, the readme's State examples compiled with the analyzer without diagnostics, and the audit had zero failures and three warnings.

One thing to watch: the record says the two changed test files compiled, not that they ran. CI will be their first recorded run, so check it before merging. The branch is also 13 commits behind master by the local, unfetched view.

I added the round 2 result and the disposition to `## Results` in `work.md`.
