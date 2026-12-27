# Decide how telemetry records a cancelled action, and correct its documentation

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 189
- 205

## Checklist

- [x] **RR-channel-14:** Do not report a cancelled action as an error (evidence gap).
- [x] **RR-channel-16:** Correct documentation and comments that no longer match the code (documentation drift).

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

## Resume note

2026-12-27

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
If the branch took TimeWarp.SourceGenerators 1.0.0-beta.24 (the audit moves outdated pins when a pin file changes) and the build now reports TW0007 or TW0001: that release deleted the `excluded_files` option. Replace each such `.editorconfig` section with one for the same files that sets the rule's `severity = none`. This is planned (timewarp-source-generators task 081); it is part of taking the pin, not a new exemption. Do not pin an older version.
If the branch took TimeWarp.Taratibu 1.0.0-beta.30 and the build reports a changed member, adapt the caller to the new API and keep the behavior.
If it parked at the evidence gate although a screenshot exists: the `covers` clause in `evidence/readme.md` counts only when every name in it is a file or route this change adds or modifies. Remove the names of deleted files from it. The page with route "/" is `evidence/page.png`.
If origin/master already took a package update that blocks this branch, merge master and take its pins and its edits. Do not solve the update a second time.
In a `covers` clause, write a file name that contains dots with its extension, for example `TimeWarp.State.Plus.lib.module.js`.
```
