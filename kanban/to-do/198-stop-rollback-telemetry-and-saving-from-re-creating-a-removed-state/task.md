# Stop rollback, telemetry and saving from re-creating a removed state

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 196
- 197

## Checklist

- [ ] **RR-x-01:** Asking the store for a removed state creates it again, and three callers do that by accident.

## What to do

Add two store operations: one finds a state and returns null when there is none, and one replaces the live instance only if it is still the expected one. Rollback uses the second. Telemetry and the save use the first, and the save is skipped for a removed state. task 205
sends the removal to the viewer.

## Findings

### RR-x-01

- **Where:** `core/store/store.cs:125-181,210-230`; `core/features/pipeline/state-transaction-behavior.cs:132,141`;
  `telemetry/state-snapshot-recorder.cs:122`; `plus/features/persistence/pipeline/persistent-state-post-processor.cs:84`
- **Final wording:** `GetState` always creates, and `IStore` has no read that does not. Both store operations in the fix match the code. The persistence case was read, not run.
- **Fix:** add two store operations. One finds a state and returns null when there is none. The other replaces the live instance only if it is still the expected one, under the per-type lock. Rollback uses the second. Telemetry and persistence use the first; telemetry
  records a removal, and persistence skips the save.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T10 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
