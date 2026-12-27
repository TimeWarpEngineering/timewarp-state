# Announce a state loaded from storage, and delete the old storage key fallback

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 197
- 198

## Checklist

- [ ] **RR-x-03:** When a state is loaded from storage, nothing announces the change.
- [ ] **RR-plus-15:** Delete the fallback to old storage keys.

## What to do

- Publish one notification after a successful load. Declare it in core, next to `StateInitializedNotification`, because Blazor and Telemetry do not reference Plus.
- Blazor re-renders on it. Telemetry records a snapshot, which today is missing only after an explicit reload.
- Delete waits that exist only to refresh the display. Keep waits that make the first displayed value the loaded one.
- Delete the fallback to old storage keys, and the text in sample 05 that explains it. Two states with the same short name can load each other's data through it. Entries saved under old keys are lost.

## Findings

### RR-x-03

- **Where:** `plus/features/persistence/load-persistent-state-request.cs:23,61-66`; `telemetry/initialized-state-snapshot-handler.cs:47-66`;
  `telemetry/state-snapshot-recorder.cs:59-67`
- **Final wording:** A load from storage does not re-render the components that already show the state. The automatic load does reach telemetry, by the accident of handler name order. Only an explicit reload leaves its copy stale. Fix: Publish one notification after a successful load, for both rendering and telemetry. Keep waits that make the first displayed value the loaded one.

### RR-plus-15

- **Where:** `plus/features/persistence/services/persistence-service.cs:6-8,43-46,59-66`; `plus/features/persistence/persistent-state-storage-key.cs:7`
- **Final wording:** The fallback reads entries under the old short name. That name is shared by every type that has it, so a state can load another state's data. Breaking old browser entries is allowed.
- **Fix:** read only the full name. Remove the case-insensitive JSON copy, which exists for the same old entries.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T11 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
