# Correct the readme, `claude.md` and overview pages

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 189
- 228

## Checklist

- [ ] **RR-consumers-06:** Correct documentation that no longer matches the code (documentation drift).

## What to do

Fix the lines listed under RR-consumers-06, and remove the Mediator version from prose. Write the package list after task 189. If task 221 lands later, it updates the list again.

## Findings

### RR-consumers-06

- **Final wording:** Every cited line was checked and is wrong as described. Fix the text, and keep version numbers only in the pin.
- **Fix:** edit the documents. Remove the Mediator version from prose, because the pin is the one place that is right.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T46 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
