# Share immutable objects instead of copying them on every action

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 215

## Checklist

- [ ] **RR-clone-06:** Share types that cannot change instead of copying them on every action.

## What to do

Share a sealed type only when every instance field in its hierarchy is visible, read-only and shareable. Keep recursive types cloned. A reference assembly is not proof, which is why task 215 comes first. Test one shared type and one with a hidden mutable field.

**Measure first:** the filter box in `timewarp-dev-tools` copies its whole repository map on every keystroke. The time was never measured.

## Findings

### RR-clone-06

- **Where:** `generator/state-clone-planner.objects.cs:42-81` (only value types can become `Share`);
  `generator/state-clone-planner.collections.cs:39-43,69-73` (a collection is shared only when its elements are)
- **Final wording:** Immutable sealed types are copied on every action. The filter box in `timewarp-dev-tools` copies its repository map. The time was not measured. Fix: Share a sealed type only when every instance field in its hierarchy is proven visible, read-only and shareable. A clean metadata check is not proof. Keep recursive types cloned.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T29 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
