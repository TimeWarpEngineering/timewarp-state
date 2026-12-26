# Make both sample 00 hosts respond to clicks outside Development

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-consumers-02:** Sample 00 server does not respond to clicks when run from build output outside Development; sample 00 auto has the same setup.

## What to do

Copy the static asset setup of sample 04 into the server and auto hosts, and into both tutorials.

## Findings

### RR-consumers-02

- **Where:** `samples/00-state-action-handler/server/sample-00-server/program.cs:42`; `samples/00-state-action-handler/auto/sample-00-auto/sample-00-auto/program.cs:38`; the same line in both tutorials (server `:112`, auto `:156`)
- **Final wording:** Both hosts call only `UseStaticFiles()`, so the Blazor script is a 404 outside Development. Fix: copy the asset setup of sample 04 into both hosts and both tutorials.
- **Fix:** do what sample 04 does, in both hosts and both tutorials: `StaticWebAssetsLoader.UseStaticWebAssets` and `MapStaticAssets`. Then check whether sample 04 still needs its `UseStaticFiles()` call.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T4 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
