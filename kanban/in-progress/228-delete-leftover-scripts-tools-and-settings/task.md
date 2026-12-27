# Delete leftover scripts, tools and settings

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 223
- 225

## Decisions

- No. The `docfx` tool is deleted.

## Checklist

- [ ] **RR-delivery-03:** Four leftover scripts duplicate `dev` commands, and three of them do the wrong thing.
- [ ] **RR-delivery-10:** Remove the local tools that nothing uses.
- [ ] **RR-delivery-13:** Delete settings, code and files that have no effect.

## What to do

- Delete `build.cs`, `clean.cs`, `package.cs` and `run-test-app.cs` in `scripts/`, with `ReadPackageId` and the two lines in `claude.md` that name scripts.
- Delete the five unused local tools. `docfx` waits for Q4.
- From RR-delivery-13, delete the solution filter, the inert rule lines and the duplicate version reader. Remove the `FileVersion` override together with the `CS7035` entry. Keep the Chromium reader and the optional tool files.

## Findings

### RR-delivery-03

- **Where:** `scripts/build.cs`, `scripts/clean.cs`, `scripts/package.cs`, `scripts/run-test-app.cs`
- **Final wording:** The four scripts build and pack 4 projects of 13, and one runs `pkill -f dotnet`. Delete them with `ReadPackageId` and the two lines in `claude.md`.
- **Fix:** delete the four files, and `ReadPackageId` in `nuget-package-isolation.cs:198-203`, which only `package.cs` calls. Correct `claude.md` and `scripts/overview.md`. `test.cs` and `e2e.cs` stay, because `dev` calls them.

### RR-delivery-10

- **Where:** `.config/dotnet-tools.json`
- **Final wording:** Only `fixie` is run. Delete the five unused tools. `docfx` depends on the docs job (Q4).
- **Fix:** delete the five unused tools. Move `docfx` to a tool manifest in `documentation/`, or delete it if the docs job is not coming back.

### RR-delivery-13

- **Final wording:** Much of the list has no effect, but `Directory.Build.targets` sets the file version and the end-to-end Chromium reader is in use. Fix: Delete the proven items and the duplicate version reader. Remove the file version override and the `CS7035` entry together. Leave the optional tool files unless someone shows they are unused.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T42 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
