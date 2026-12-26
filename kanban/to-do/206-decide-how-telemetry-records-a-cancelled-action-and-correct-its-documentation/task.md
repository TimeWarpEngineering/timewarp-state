# Decide how telemetry records a cancelled action, and correct its documentation

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 189
- 205

## Checklist

- [ ] **RR-channel-14:** Do not report a cancelled action as an error (evidence gap).
- [ ] **RR-channel-16:** Correct documentation and comments that no longer match the code (documentation drift).

## What to do

- Write the rule in the telemetry Design region. Proposed: a cancelled request gets a tag and no error, and an unrelated timeout stays an error. `IsCancellationRequested` alone cannot tell them apart.
- Correct the readme and comments: exception data is still sent when snapshots are off, a skipped snapshot is logged at Debug level, there are two ingest routes, and there is a browser exporter.

## Findings

### RR-channel-14

- **Where:** `telemetry/telemetry-behavior.cs:127-132`
- **Final wording:** A cancelled request is stored as a failed span with its exception. No source says what telemetry should do. Fix: Write the rule in the telemetry Design region: request cancellation gets a tag and no error, and an unrelated timeout stays an error. The token flag alone cannot tell them apart.

### RR-channel-16

- **Final wording:** The Design region and readme leave out the recorded exception, the Debug level of skipped snapshots, the second ingest route and the browser exporter. Fix: Correct those texts. The Hosting and App readme sections go with RR-channel-10.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T18 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
