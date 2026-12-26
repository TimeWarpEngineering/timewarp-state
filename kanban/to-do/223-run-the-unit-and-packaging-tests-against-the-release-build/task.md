# Run the unit and packaging tests against the Release build

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-delivery-05:** Test the Release build that ships, and build it once.

## What to do

Find the suites by their Fixie reference and run them with `--configuration Release --no-build`. `dev test` alone must still build first. Leave the end-to-end clean step as it is.

## Findings

### RR-delivery-05

- **Where:** `scripts/test.cs:43-122`; `scripts/e2e-build.cs:68`; `endpoints/pack-command.cs:167-183`
- **Final wording:** The nine unit suites and the packaging tests are built again and run in Debug after a Release build. The end-to-end app is already Release. Fix: Find the suites by their Fixie reference and run them in Release without building. `dev test` alone must still build. Leave the end-to-end clean.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T37 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
