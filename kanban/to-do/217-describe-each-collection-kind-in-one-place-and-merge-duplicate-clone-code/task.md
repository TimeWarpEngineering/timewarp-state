# Describe each collection kind in one place, and merge duplicate clone code

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 215
- 216

## Checklist

- [ ] **RR-clone-07:** One table row per collection kind.
- [ ] **RR-clone-08:** Delete duplicated and redundant planner code.

## What to do

One table row per kind, with required members. Merge the two construction emitters, and keep the fallback to the constructor accessor. The golden file must not change.

## Findings

### RR-clone-07

- **Where:** `generator/state-clone-collection-kind.cs:11-40`; `generator/state-clone-type-catalog.cs:241-267`;
  `generator/state-clone-planner.collections.cs:39,84-102,120-183,230-293,313-334,410-440`;
  `generator/state-clone-planner.construction.cs:131-137`
- **Final wording:** A collection kind is named in seven or more places and nothing ties them together. RR-clone-04 is one result. Fix: one row per kind, with required members.
- **Fix:** one table row per kind with its metadata name, whether it is a dictionary, whether it is immutable, how its comparer is read, how it is created, and
  how an item is added. Derive the case lists and the predicates from the table.

### RR-clone-08

- **Final wording:** The construction text is emitted in two places, and a dispatch depth and two name checks are redundant. Fix: Merge them, but keep the fallback to the constructor accessor. Keep the Design sentences on output equality and history. The golden file is the check.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T30 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
