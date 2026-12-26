# Handle a store reset while a tracked action runs

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 196

## Checklist

- [ ] **RR-plus-05:** When the store is reset while a tracked action runs, completing that action throws, and the error text is misleading.

## What to do

A completion that started before the reset is ignored. A real mismatch still reports the intended message, built with `string.Join`. Returning early for every empty list would hide real mismatches. Test an empty list and one that a new action has filled again.

## Findings

### RR-plus-05

- **Where:** `plus/features/action-tracking/action-tracking-state/action-tracking-state.complete-processing.cs:38-50`;
  `plus/features/action-tracking/pipeline/action-tracking-behavior.cs:64-73`
- **Final wording:** A reset during a tracked action makes its completion throw on an empty list, before the intended message is built. Fix: Tell a completion from before the reset apart from a real mismatch, keep the message for the second, and use `string.Join`. Test an empty and a refilled list.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T12 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
