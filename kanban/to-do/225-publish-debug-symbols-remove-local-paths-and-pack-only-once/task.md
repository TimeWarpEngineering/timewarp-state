# Publish debug symbols, remove local paths, and pack only once

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-delivery-02:** Debug symbols are built for every package and never published.
- [ ] **RR-delivery-04:** Stop creating packages on every build.
- [ ] **RR-delivery-09:** Keep local folder names out of the published packages.

## What to do

- Embed the symbols in the DLLs and delete the separate symbol settings.
- Set `ContinuousIntegrationBuild` in `dev pack`, so no DLL contains a local folder name.
- Delete the automatic packing and its `=false` overrides.

**Done when:** the package test finds embedded symbols and no worktree path in every packed library DLL. That includes the three analyzer DLLs inside `TimeWarp.State`.

## Findings

### RR-delivery-02

- **Where:** `source/Directory.Build.props:23-29`; `.github/workflows/workflow.yml:166`; `endpoints/ci-command.cs:99`; `endpoints/workflow/nuget-push-service.cs:37-39`
- **Final wording:** The eight library packages produce symbol packages that the release never publishes. DevTools.App produces none. Fix: Embed the symbols and delete the separate symbol settings. The package test requires embedded symbols.

### RR-delivery-04

- **Where:** `source/Directory.Build.props:20`; also set in `timewarp-state.csproj:9` and `timewarp-state-policies.csproj:7`
- **Final wording:** `dev build` creates eight packages that the later pack step deletes. They are not the ones that miss web assets, and the time was not measured. Fix: Delete the automatic packing and the `=false` overrides.

### RR-delivery-09

- **Where:** `Directory.Build.props`; `endpoints/pack-command.cs:91-97`
- **Final wording:** Both rounds confirm the local path in the published DLL. Round 2 upholds the original fix, a CI build property on `dev pack`, and the check below agrees. All four packed DLLs in `TimeWarp.State` need it, the analyzers included.
- **Fix:** pass `ContinuousIntegrationBuild=true` in `dev pack`. Make this change with RR-delivery-02, because embedded symbols would add more local paths.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T39 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
