# Read CommitDate as UTC in the assembly extensions

## Description

`source/timewarp-state-plus/extensions/assembly-extensions.cs` parses the `CommitDate` attribute without saying which time zone it is in. TimeWarp.Build.Tasks writes UTC and will later end the value with `Z`. Until this code reads it as UTC, that change would make the version dialog show local time.

## Checklist

- [ ] Parse with `CultureInfo.InvariantCulture` and `DateTimeStyles.AdjustToUniversal`
- [ ] A test covers one value with `Z` and one without. Both give the same UTC time
- [ ] Say in `work.md` which release carries the change. The timewarp-build-tasks change waits for that release

The change is safe on its own: a value without a zone reads the same as today. This task does not cut a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-25), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven approved filing this on 2026-12-25. It is recommendation T3 of the repository review in timewarp-build-tasks task 030. Read `repo-review/recommendations.md` and the findings RR-package-04 in `repo-review/disposition.md` there first: they hold the evidence and the exact fix. The review looked at the code of 2026-12-23, so check that each place still looks the same.
