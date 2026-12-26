# Run CI for every file that can ship, and delete old package refs

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-delivery-08:** Use one rule for which paths can ship.
- [ ] **RR-delivery-12:** Delete the package refs that `dev ci` leaves on the remote.

## What to do

- Add `.editorconfig`, `BannedSymbols.txt`, `.config/**` and `.tools/**` to the push filter, and test the filter against the release guard's list. Do not switch to `paths-ignore`.
- Name the manual workflow run in the release error message.
- Delete old `dev ci` package refs by age, across the whole namespace.

## Findings

### RR-delivery-08

- **Where:** `.github/workflows/workflow.yml:17-36`; `.tools/timewarp/dev-cli/dev.jsonc:7-12`; `endpoints/workflow/release-pipeline.cs:226`
- **Final wording:** The push filter leaves out files that the release guard counts as shipping. Merge `6ec25a6e` got no run for that reason. Fix: Add `.editorconfig`, `BannedSymbols.txt`, `.config/**` and `.tools/**` to the filter and test it. Do not switch to `paths-ignore`. Name the manual run in the release message.

### RR-delivery-12

- **Where:** `endpoints/ci-command.cs:170-219`; `scripts/ci-fast-path-gate.ps1:110-111`
- **Final wording:** Each new tree adds a package ref that nothing deletes. Round 1 counted 27. The size is an estimate. Fix: Delete refs by age across the whole namespace. The server may free the space later.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T41 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
