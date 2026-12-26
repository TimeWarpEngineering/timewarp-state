# Give each end-to-end run its own server and port

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-delivery-01:** Two end-to-end runs at the same time can test the wrong build and record a pass.

## What to do

- Pick a free port per run and pass it as `SutPort`. Remove the fixed 7011 from `tests/test-app/test-app-client/program.cs:69`.
- Count the server as ready only when its own output says that it is listening. Fail when its process has exited.

**Done when:** `SutHost` refuses a port that another process already answers on. Until then, two worktrees that run `dev ci` at once can record a pass for the wrong build.

## Findings

### RR-delivery-01

- **Where:** `scripts/e2e.cs:47,59,118-127`; `scripts/e2e-sut-host.cs:70-105`; `tests/test-app-end-to-end-tests/configuration.cs:16`
- **Final wording:** The port is fixed, and any answer on it counts as ready. Two walks at once can test one build and record a pass for the other. Fix: a free port, and ready only from this run's own server.
- **Fix:** count the server as ready only when its own output says that it is listening, and fail if its process has exited. Then give each run a free port. The tests already read `SutPort`, but the script never sets it, and the
  client has 7011 fixed in `tests/test-app/test-app-client/program.cs:69` (owned by `consumers`).

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T2 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
