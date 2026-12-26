# Delete the timers feature from Plus

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- Yes. The timers feature is deleted from Plus.

## Checklist

- [ ] **RR-plus-09:** Constructed: actions sent by a timer handler count as user activity, so a warning can postpone the timeout it warns about.
- [ ] **RR-plus-10:** Constructed: `TimerState` replaces its synchronization context each time it is cloned.
- [ ] **RR-plus-17:** Delete code that nothing uses.

## What to do

Delete `plus/features/timers/`, its tests and its readme. RR-plus-09 and RR-plus-10 then need no fix. If timers stay, let an action opt out of counting as activity, and pass the existing synchronization context to each clone.

## Findings

### RR-plus-09

- **Where:** `plus/features/timers/multi-timer-post-processor.cs:20-23,44-52`; `plus/features/timers/readme.md:19-37`
- **Final wording:** Every request that is not internal counts as activity, by design. A warning handler that sends an action postpones the longer timer. No org host uses it. Fix: Delete timers (Q1), or add a way to opt out of counting as activity.

### RR-plus-10

- **Where:** `plus/features/timers/timer-state/timer-state.cs:13-14,34,49-60`
- **Final wording:** Each clone captures the context again. Fix: pass the existing one on. Not needed if timers are deleted (Q1).
- **Fix:** pass the existing context to the clone.

### RR-plus-17

- **Final wording:** Part of the list is in use: two hosts import `download-file.js`, the test app uses the theme, and the absence test guards a removal. Fix: Delete the unused interface, the unread attribute, the template tests and the duplicate setting. Move the notifier with RR-plus-04. Keep the boundary cases of the go-back tests. Timers are Q1.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T32 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
