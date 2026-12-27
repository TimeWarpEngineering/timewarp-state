# Make `verify-samples` start the samples and fail on missing ones

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 190
- 193
- 189

## Checklist

- [ ] **RR-delivery-07:** `verify-samples` passes when the sample it should check is missing.
- [ ] **RR-x-05:** No check ever starts a sample, and two start-up faults got through.

## What to do

- Fail when the samples folder, the packaged consumer or the trimmed-publish sample is missing.
- Run samples 07 and 09 and use their exit codes.
- Start each server sample in Production and request the page and `blazor.web.js`. Open the WebAssembly samples in the browser that the end-to-end stage installs.

## Findings

### RR-delivery-07

- **Where:** `endpoints/verify-samples-command.cs:53-72,99-103,147-159`
- **Final wording:** The command succeeds when the samples folder, the packaged consumer or the trimmed-publish sample is missing. Renaming an ordinary sample is still found. Fix: Return a failure for each missing input, with a test for each.

### RR-x-05

- **Where:** `tools/dev-cli/endpoints/verify-samples-command.cs:27,79-85,113-119`; `samples/07-console/sample-07-console/program.cs:31`;
  `samples/09-declared-actions/sample-09-console/program.cs:43`
- **Final wording:** The command builds and publishes but never starts a sample. Fix the two sample faults first, or the new check fails.
- **Fix:** run 07 and 09 and use their exit code. Start each server sample in Production and request the page and `blazor.web.js`. Open the WebAssembly samples in the browser that the end-to-end stage already installs.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T44 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
