# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 567fd48aa77be6236ce622be0edd87c3ff8016fc..d92da8d77a34e534fb886b2069ea4ad5c04bcf65
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Reviewer summary

Round 1 review of task 187 is clean: no findings. `AssemblyInfo.CommitDate` now parses with the invariant culture and AssumeUniversal | AdjustToUniversal. Values with and without `Z` give the same UTC time, and values without a zone keep their clock time.

The restated goal matches the task and the originating recommendation (T3 / RR-package-04 in timewarp-build-tasks task 030). `work.md` names 12.0.0-beta.27 as the release that carries the change; the latest tag here is beta.26.

Test run: the implementer recorded that the new test compiled, but not that it passed. I suspected the faked Assembly metadata might not reach `CommitDate`, so I ran the already built test assembly with `TZ=Asia/Bangkok` and `dotnet vstest --TestCaseFilter:"FullyQualifiedName~CommitDate_Should_"`. Both new cases passed. The adapter ignored the filter, so the whole Plus test project ran instead of one test: 56 passed, 1 skipped (a sample skip). I did not run a build, `dev test`, an audit or the hooks.

I added the review disposition to `work.md` and left it unstaged.

Follow-up: timewarp-build-tasks T5 must wait until beta.27 is published before it adds the `Z`. The branch is 3 commits behind master; those commits only touch kanban files.
