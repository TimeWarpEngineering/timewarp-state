# Collect coverage from the unit suites

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 223

## Decisions

- CI collects code coverage from the unit suites.

## Checklist

- [x] **RR-delivery-06:** The coverage report covers only the tests themselves.

## What to do

The collector sees only the end-to-end test assembly today, so the report says nothing about the product. Collect from the suites of task 223 instead.

## Findings

### RR-delivery-06

- **Where:** `scripts/e2e-tests.cs:8-12,25`; `.github/workflows/workflow.yml:135-151`
- **Final wording:** The collector sees only the test assembly, and nothing reads the result. Collect from the unit suites or delete it (Q3).
- **Fix:** the owner chooses. Either collect coverage from the unit tests, or delete the collector, the upload step and `PrepareCoverageDirectory`, and record the exception under `[ganda.audit]`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T38 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
Resume note from the coordinator (CodeAlta session), 2026-12-27.
The merge was refused because both this branch and master changed `.github/workflows/workflow.yml`, so the merge commit itself would have written a new version of that file. origin/master is now merged into this branch. Let CI pass on the new head, then merge as usual. If origin/master changed that file again, merge it into the branch again first.
```
