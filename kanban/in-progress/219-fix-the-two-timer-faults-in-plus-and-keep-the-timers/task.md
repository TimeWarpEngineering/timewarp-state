# Fix the two timer faults in Plus and keep the timers

## Description

The repository review found two faults in the timers of `TimeWarp.State.Plus`, and a readme that no longer matches the code. The review suggested deleting the feature, because no app of ours uses it. It stays: a State user outside our organization sent a pull request to repair it.

## Decisions

- Steven, 2026-12-27: keep the timers and fix them. The evidence for a real user is https://github.com/TimeWarpEngineering/timewarp-state/pull/570 by nhwilly. The fix from it landed in https://github.com/TimeWarpEngineering/timewarp-state/pull/592.

## Checklist

- [x] **RR-plus-09:** Constructed: actions sent by a timer handler count as user activity, so a warning can postpone the timeout it warns about.
- [x] **RR-plus-10:** Constructed: `TimerState` replaces its synchronization context each time it is cloned.
- [x] **RR-plus-18, the timers part:** the timers readme does not match the code.

## What to do

- Let an action opt out of counting as user activity, so that an action sent by a timer handler does not postpone the longer timer. Every other request keeps counting, as it does by design today. Restart the timers with a direct call instead of an action, if that stays simple.
- Pass the existing synchronization context to each clone of `TimerState`, and correct the Design region if it says something else.
- In `plus/features/timers/readme.md`, return `ValueTask` in the example handler and remove the registration by hand, which the generated mediator already does. Describe the way to opt out.
- Test the first fault with the two timers of the readme and a warning handler that sends an action. Test the second by cloning the state while there is no current context, and expect the first context to be kept.

Do not delete the feature, its tests or its public API.

## Findings

### RR-plus-09

- **Where:** `plus/features/timers/multi-timer-post-processor.cs:20-23,44-52`; `plus/features/timers/readme.md:19-37`
- **Final wording:** Every request that is not internal counts as activity, by design. A warning handler that sends an action postpones the longer timer. No org host uses it. Fix: add a way to opt out of counting as activity.

### RR-plus-10

- **Where:** `plus/features/timers/timer-state/timer-state.cs:13-14,34,49-60`
- **Final wording:** Each clone captures the context again. Fix: pass the existing one on.
- **Fix:** pass the existing context to the clone.

### RR-plus-18

- **Where:** `plus/features/timers/readme.md:46,70`
- **Final wording:** the example handler returns `Task`, but the contract is `ValueTask`. It also registers the handler by hand, which the generated mediator already does. The other texts of this finding belong to task 220.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T32 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`. Steven changed the answer to the owner question about timers on 2026-12-27.
