# Fix disposal, ids and the token in the base components, and make `GetState` cheaper

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 207

## Checklist

- [ ] **RR-blazor-06:** Constructed: `TimeWarpStateInputComponent` skips the disposal of `InputBase`.
- [ ] **RR-blazor-07:** Constructed: two generic inputs can share an `Id`, and the second never subscribes.
- [ ] **RR-blazor-08:** Constructed: reading `CancellationToken` after disposal throws.
- [ ] **RR-blazor-15:** `GetState` repeats work on every read, and its documentation has drifted.

## What to do

- `TimeWarpStateInputComponent`: override `Dispose(bool)` instead of listing `IDisposable` again, and count ids by name, so two generic inputs never share one.
- Store the cancellation token once, so reading it after disposal does not throw.
- In `Subscriptions.Add`, check for the key before building the entry. Delete `timewarp-state-component.md` and correct the Design example.

## Findings

### RR-blazor-06

- **Where:** `blazor/components/timewarp-state-input-component.cs:17,53-57`
- **Final wording:** Re-listing `IDisposable` hides the disposal of `InputBase`. Fix: drop it from the base list and override `Dispose(bool)`.
- **Fix:** remove `IDisposable` from the list and override `Dispose(bool)` to remove the subscriptions, then call the base method.

### RR-blazor-07

- **Where:** `blazor/components/timewarp-state-input-component.cs:19-25,60-67`; `source/timewarp-state/subscriptions.cs:150-153`
- **Final wording:** Two closed forms of one generic input get the same `Id`. Fix: count by name, as `TimeWarpStateComponent` does.
- **Fix:** count per name, as `TimeWarpStateComponent` does, in one shared helper. Delete the public `InstanceCounter` class.

### RR-blazor-08

- **Where:** `component.cs:33-34,65-70`
- **Final wording:** Reading `Token` on a disposed source throws. Fix: store the token once.
- **Fix:** read the token once in the constructor and return the stored value. A stored token still reports that it is cancelled.

### RR-blazor-15

- **Where:** `component.cs:78-80`; `timewarp-state-input-component.cs:48-50`; `source/timewarp-state/subscriptions.cs:41-53`;
  `blazor/components/timewarp-state-component.md`; `component.register-render-trigger.cs:44`
- **Final wording:** Each read allocates and looks up again before it finds the existing entry. The cost is not measured. Fix: check first inside the existing lock, delete the sidecar page, and correct the Design example.
- **Fix:** delete the render-kind call from both `GetState` methods. In `Subscriptions.Add`, check for the key before building the entry (that file belongs to `core`).

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T21 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
