## Goal (implementer restatement)

Fix the two timer faults in Plus and keep the timers
- **RR-plus-09:** Constructed: actions sent by a timer handler count as user activity, so a warning can postpone the timeout it warns about.
- **RR-plus-10:** Constructed: `TimerState` replaces its synchronization context each time it is cloned.
- **RR-plus-18, the timers part:** the timers readme does not match the code.
- Let an action opt out of counting as user activity, so that an action sent by a timer handler does not postpone the longer timer. Every other request keeps counting, as it does by design today. Restart the timers with a direct call instead of an action, if that stays simple.
- Pass the existing synchronization context to each clone of `TimerState`, and correct the Design region if it says something else.
- In `plus/features/timers/readme.md`, return `ValueTask` in the example handler and remove the registration by hand, which the generated mediator already does. Describe the way to opt out.
- Test the first fault with the two timers of the readme and a warning handler that sends an action. Test the second by cloning the state while there is no current context, and expect the first context to be kept.
Do not delete the feature, its tests or its public API.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Implementation: Codex task 219 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:55:42Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d2ab2fea-a3f5-4816-b566-2eb6db294b37, max-turns 80, artifacts verdict.json — 2026-12-27T09:57:52Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T10:00:49Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

Fix pass 2 addressed M1–M4. The warning action now lives inside a SessionState action set. The examples use the generated TimerState methods again. The processor explains why it sends directly, and troubleshooting points to generated handler discovery.

Confirmed the processor skipped only internal requests, the clone recaptured the current context, and the example registered the handler by hand and returned Task. Kept the internal reset action because the public processor takes a sender and a direct reset would require access to the store.

## Results

Timer handlers can send an `INonActivityAction` without extending a session. Ordinary requests still reset activity timers. TimerState clones preserve the original synchronization context and share the running timers. Updated the readme to explain the opt-out, generated handler registration and one-shot timers, and added regression coverage for both faults.

### Review

- Round 1, effort 1, roster `general`: 1 bug, 2 suggestions, 1 nit, all sent to a fix pass. Files: `review/review-framework.md`, `review/round-1/`.
- Round 2, effort 1, roster `general`: M1, M2, M3 and M4 fixed, no new findings. Files: `review/round-2/`.
- Disposition: `clean`. Final counts: 0 open, 4 fixed (1 bug, 2 suggestions, 1 nit), 0 wontfix.

### How to validate

- Smoke — configure the five-minute warning and ten-minute expiration and send an opted-out warning action. Clone a state created on a circuit after clearing the current context and dispatch an elapsed event on the clone.
- Expect — the warning runs without a reset, expiration stays at ten minutes, and the clone posts to the original circuit. A regular user action still resets both timers.
- `./bin/dev build` passed with zero warnings and errors after correcting TWA0023 parameter names.
- `tests/timewarp-state-plus-tests/features/timers/multi-timer-post-processor-tests.cs` compiled. Fixie test without a `#if !JARIBU_MULTI` guard, so CI runs it.
- `tests/timewarp-state-plus-tests/features/timers/timer-elapsed-tests.cs` compiled. Fixie test without a `#if !JARIBU_MULTI` guard, so CI runs it.
- `ganda repo audit --fix` passed 46 checks with zero failures and three warnings (build-code-style, pull-request-id-token, written-paths).

#### Round 1 fixes

- `./bin/dev build` passed with zero warnings and errors.
- Compiled the readme's SessionState and TimerState calls with the .NET 11 C# compiler and timewarp-state-analyzer against the Release assemblies. No diagnostics.
- No test file changed or was named in a finding. The processor change is a comment only. The two Fixie files above remain CI coverage.
- `ganda repo audit --fix` passed 46 checks with zero failures and three warnings (build-code-style, pull-request-id-token, written-paths).
