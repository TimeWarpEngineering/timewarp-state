## Session

2026-12-27, task 223, implementer in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:36:43Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 43205c27-3f3d-490e-ad53-8adbff75b314, max-turns 120, artifacts verdict.json — 2026-12-27T10:39:37Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T10:42:00Z

## Goal (implementer restatement)

- Run the unit and packaging tests against the Release build.
- RR-delivery-05: Test the Release build that ships, and build it once.
- Find the suites by their Fixie reference and run them with `--configuration Release --no-build`.
- `dev test` alone must still build first.
- Leave the end-to-end clean step as it is.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

The nine build/run pairs in scripts/test.cs defaulted to Debug. Pack already built the packaging suite in Release but Fixie defaulted to Debug. The solution includes all ten projects. The end-to-end clean still uses the default configuration and the app builds in Release.

## Results

The CI pipeline now reuses its Release build for the nine unit suites and the packaging suite. The runner discovers solution test projects by their TimeWarp.Fixie reference and leaves package checks until after packing. Standalone dev test builds the filtered solution first. Standalone pack and verify-samples still build the packaging project before running it. The end-to-end clean step is unchanged. The testing instructions now use `./bin/dev test` so local runs build the current source before running Fixie.

### How to validate

- Smoke — `dotnet run --file tools/dev-cli/dev.cs -- self-install` succeeded. `./bin/dev build` passed with zero warnings and errors.
- `dotnet run --file scripts/test.cs -- --help` passed after fixing two TWA0023 lambda parameter names. The script is a runner, with no JARIBU_MULTI guard. No standalone test files cover the changed handlers.
- Smoke — with a temporary recording dotnet on PATH for child processes, ran the real SDK's `dotnet run --file scripts/test.cs --no-build`. Observed one tool restore and nine distinct Fixie calls with `--configuration Release --no-build`, excluding packaging. No project builds were requested.
- `dotnet tool restore` passed.
- `dotnet tool run fixie -- timewarp-state-telemetry-tests --configuration Release --no-build` passed all 26 tests.
- `dotnet tool run fixie -- timewarp-state-packaging-tests --configuration Release --no-build` passed all 4 tests against packages from the build.
- Expect CI to run all nine suites after a single solution build and check package contents after pack. On a fresh checkout, expect standalone `dev test` to build Release before running Fixie. The full suite is left to CI.
- `ganda repo audit --fix` passed 46 checks with zero failures and three warnings (build-code-style, pull-request-id-token, written-paths).

### Fix pass 2 validation

- `./bin/dev build` passed with zero warnings and errors.
- Smoke — checked the command in `claude.md` against `./bin/dev --capabilities` and the test and build handlers. Expect `./bin/dev test` to build Release and stop on failure before invoking the runner.
- `scripts/test.cs` is the runner named in M1 and has no `#if !JARIBU_MULTI` guard. No standalone tests changed or were named. CI runs the full suite.
- `ganda repo audit --fix` passed with 45 checks passed, zero failures and four warnings (build-code-style, kanban-landed for live task 225, pull-request-id-token, written-paths).

### Review disposition

- Round 1, effort 2, roster `general`, reviewed at b3b8f63a. Files are under `review/` (`review-framework.md`, `round-1/merged.md`).
- Round 2, effort 1, roster `general`, reviewed at 07d40ce8 (the fix pass delta). No new findings. Files are under `round-2/`.
- Disposition: clean. Final counts: 0 open, 1 suggestion fixed (M1), 0 wontfix.
- M1: Updated `claude.md:22` to use `./bin/dev test` and identify the Fixie unit suites.
- Targeted check: the inlining and garbage-collection tests in `timewarp-state-tests` (6 tests) pass in Release with `--no-build`.
