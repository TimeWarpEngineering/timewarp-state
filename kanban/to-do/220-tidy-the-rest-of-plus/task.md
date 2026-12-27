# Tidy the rest of Plus

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 218
- 219
- 187

## Decisions

- Steven, 2026-12-27: the timers stay. Task 219 fixes them and corrects their readme. Leave `plus/features/timers/` alone here.

## Checklist

- [ ] **RR-plus-06:** `AssemblyInfo.ShortHash` returns the last six characters of the commit hash.
- [ ] **RR-plus-13:** Constructed: clearing a cacheable state leaves its cache valid, unless each author remembers to invalidate it.
- [ ] **RR-plus-17:** Delete code that nothing uses.
- [ ] **RR-plus-18:** Correct documentation and comments that no longer match the code.

## What to do

- `ShortHash` returns the first seven characters, so Git can look it up. A test in `timewarp-architecture` expects the last six and must change when it upgrades.
- `TimeWarpCacheableState` clears its cache key and then asks the derived state to clear its data. Derived states in `timewarp-architecture` and Copic need an edit.
- Delete the unused cache interface, the unread assembly attribute, the template tests and the duplicate package setting. Before deleting `go-back-repro-tests.cs`, keep its exact-depth and single-entry cases.
- Correct the readme texts and comments listed under RR-plus-18.
- **Keep** `download-file.js` and `theme/`. Two hosts import the first, and backlog task 110 plans to finish the second.

Task 187 edits the same `assembly-extensions.cs`. Do one after the other.

## Findings

### RR-plus-06

- **Where:** `plus/extensions/assembly-extensions.cs:18,71`
- **Final wording:** `ShortHash` returns the last six characters on purpose: its Design comment and a test in `timewarp-architecture` say so. Git cannot look up a suffix. Fix: Return the first seven characters and change that test with it, or delete the property.

### RR-plus-13

- **Where:** `plus/state/timewarp-cacheable-state.cs:24-36,68-72`
- **Final wording:** Clearing a cacheable state's data without its cache key can skip the next fetch until the cache expires. No org app does both on one instance in time. Fix: The base class invalidates the cache and then asks the derived state to clear its data.

### RR-plus-17

- **Final wording:** Part of the list is in use: two hosts import `download-file.js`, the test app uses the theme, and the absence test guards a removal. Fix: Delete the unused interface, the unread attribute, the template tests and the duplicate setting. Move the notifier with RR-plus-04. Keep the boundary cases of the go-back tests. The timers stay.

### RR-plus-18

- **Final wording:** Every listed text disagrees with the code. The `TwPageTitle` comment belongs to RR-plus-04.
- **Fix:** edit the text. Rename the file to `active-action-behavior.cs`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T33 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
