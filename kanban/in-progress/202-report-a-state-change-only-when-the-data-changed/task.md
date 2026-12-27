# Report a state change only when the data changed

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 198

## Checklist

- [ ] **RR-channel-01:** Every action is reported as a state change, even when it changed nothing.
- [ ] **RR-channel-13:** Use the cached JSON type information.
- [ ] **RR-x-07:** Test the store's lifetime rules with the real store.

## What to do

Build one copy of the JSON options for telemetry, with a modifier that leaves out `State<T>.Guid`, and read type information from it with `TryGetTypeInfo`. Do not put `[JsonIgnore]` on `Guid`, because stored states restore it. Test an action that changes nothing through
the real transaction. Use an isolated host, because adding telemetry to `test-app-client` changes the app that the end-to-end tests run.

## Findings

### RR-channel-01

- **Where:** `telemetry/state-snapshot-cache.cs:28-31`; `telemetry/state-snapshot-recorder.cs:60-64`; `source/timewarp-state/state/state.cs:39-40`
- **Final wording:** With snapshots and the default transaction on, a later action on a captured `State<T>` is sent as a change only because the clone has a new `Guid`. Fix: Leave the `Guid` out of the telemetry JSON only. Test an action that changes nothing through the real pipeline.

### RR-channel-13

- **Where:** `telemetry/state-snapshot-recorder.cs:27-28`
- **Final wording:** The recorder asks the resolver, which builds new type information each time. `TryGetTypeInfo` on the options returns the cached one. The cost is not measured. Do it with RR-channel-01.
- **Fix:** call `JsonSerializerOptions.TryGetTypeInfo`.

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

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T14 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
