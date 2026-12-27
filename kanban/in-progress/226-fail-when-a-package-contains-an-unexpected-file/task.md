# Fail when a package contains an unexpected file

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 194
- 189
- 225

## Checklist

- [ ] **RR-delivery-11:** Make the package test reject files that should not ship.

## What to do

Check each entry against an allowed list, with patterns for names that change. Keep the parser fixtures.

## Findings

### RR-delivery-11

- **Where:** `tests/timewarp-state-packaging-tests/nupkg-content-tests.cs:129-172`
- **Final wording:** The package test checks that required files exist and ignores extra ones. That is how Blazor's `tsconfig.json` shipped. Fix: Check entries against an allowed list with patterns for changing names. Keep the parser fixtures.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T40 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
