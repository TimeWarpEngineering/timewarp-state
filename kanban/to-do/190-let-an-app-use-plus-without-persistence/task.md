# Let an app use Plus without persistence

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-plus-01:** An app that references Plus but does not call `AddTimeWarpStatePersistence()` fails to start in Development.

## What to do

Make `IPersistenceService` optional in the handler of `plus/features/persistence/load-persistent-state-request.cs`. Today the container checks every handler in Development, so samples 02 and 03 should fail at startup.

**Done when:** a host that references Plus, and does not call `AddTimeWarpStatePersistence()`, starts in Development.

## Findings

### RR-plus-01

- **Where:** `plus/features/persistence/load-persistent-state-request.cs:30-46`; `plus/extensions/service-collection-extensions.cs:31-35`;
  `samples/02-action-tracking/wasm/sample-02-wasm/program.cs:32-43`; `samples/03-routing/wasm/sample-03-wasm/program.cs:30-33`
- **Final wording:** The container validates every handler in Development, and `IPersistenceService` is not registered. Samples 02 and 03 have this shape. Fix: make the dependency optional.
- **Fix:** make `IPersistenceService` an optional dependency of the handler, as the storage services already are, and log a warning when a `[PersistentState]` state asks
  to load.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T1 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
