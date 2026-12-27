# Make all five tutorials work when followed

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 190
- 193

## Checklist

- [ ] **RR-consumers-01:** Following any of the five tutorials gives code that does not compile or does not start.

## What to do

Take the code from the compiled samples instead of keeping a copy. Correct the install steps, versions and links. **Done when:** following each tutorial in an empty folder gives a working app.

## Findings

### RR-consumers-01

- **Where:** `samples/00-state-action-handler/{auto,server,wasm}/overview.md`; `samples/02-action-tracking/wasm/overview.md`; `samples/03-routing/wasm/overview.md`
- **Final wording:** None of the five tutorials gives a working app when followed. The samples beside them are right. Fix: Take the code from the compiled samples, and correct the install steps, versions and links.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T43 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
