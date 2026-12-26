# Keep one store entry per state that owns its token, lock and disposal

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 195

## Checklist

- [ ] **RR-core-09:** One store entry per state would replace four parallel dictionaries.
- [ ] **RR-core-01:** `RemoveState` and `Reset` do not cancel running actions.
- [ ] **RR-core-03:** The store never disposes the states it holds or removes.
- [ ] **RR-x-07:** Test the store's lifetime rules with the real store.

## What to do

- Replace the four dictionaries in `core/store/store.cs:30-37` with one private entry per state. The entry holds the instance, the lock, the token source and the initialization task.
- Dispatched actions get the entry's token, so `RemoveState` and `Reset` cancel actions that are already running.
- The store disposes the live state on removal and at the end of its scope. Keep creating states through the container.
- Keep `IsDisposed` out of the clone. Otherwise a clone of a disposed state is never disposed.

Test with the real store: removal while an action runs, and an initialization that fails. A small leak stays, because the container holds each first instance until the scope ends.

## Findings

### RR-core-09

- **Where:** `source/timewarp-state/store/store.cs:30-32,37`
- **Final wording:** Four dictionaries share one key and are updated by hand in every store operation (`store.cs:30-37`). One private entry per state is the base for the other store fixes.
- **Fix:** a private `StateEntry` class holding the lock, the live and previous instances, the initialization task and the
  token source. Its operations are get-or-create, commit, roll back if still expected, and remove. Nothing outside the
  entry touches its fields. A Ramani machine is not proposed: the entry has two states, present and absent.

### RR-core-01

- **Where:** `source/timewarp-state/state/state.cs:23-25,69-75`;
  `source/timewarp-state/features/pipeline/state-transaction-behavior.cs:85-89,110`;
  `source/timewarp-state/store/store.cs:203-206`
- **Final wording:** The dispatched token belongs to the instance from before the clone, and `store.cs:203-206` cancels only the live clone. Fix: the store entry owns the token source (with RR-core-09).
- **Fix:** give the token source the lifetime of the store entry, not of the instance. Either the store owns it
  (RR-core-09), or the behavior carries it to the clone the way it already carries `Sender` (line 89).

### RR-core-03

- **Where:** `source/timewarp-state/store/store.cs:25,148,191-208`; `source/timewarp-state/state/state.cs:20,77-93`
- **Final wording:** `Store` is not disposable, and `RemoveStateByName` cancels but does not dispose (`store.cs:191-208`). Use the fix from synthesis Corrections: keep the container, dispose the live state on removal and at the end of the scope, and keep `IsDisposed` out of the clone.
- **Fix:** make `Store` own its instances. Dispose the live state on remove and on store disposal, and create states
  with `ActivatorUtilities` or a factory so the container does not track them. Decide who disposes a replaced
  instance: a rollback may still need it, and shared resources such as the timers must survive a clone.

### RR-x-07

- **Where:** `tests/timewarp-state-tests/pipeline/state-transaction-behavior-fakes.cs:20-43`;
  `tests/timewarp-state-tests/pipeline/state-initialization-pre-processor-tests.cs:63-87`; `tests/timewarp-state-telemetry-tests/recording-store.cs`;
  `tests/client-integration-tests/infrastructure/`
- **Final wording:** Some lifetime cases are not tested: removal during an action, a failed initialization, and a new clone with equal data. The fakes explain only part of it. Fix: Focused tests with the real store and an in-memory storage double. Do not add telemetry to `test-app-client`, because that changes the app the end-to-end tests run.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T8 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
