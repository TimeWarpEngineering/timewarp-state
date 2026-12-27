## Goal (implementer restatement)

- Fail when a package contains an unexpected file.
- RR-delivery-11: Make the package test reject files that should not ship.
- Check each entry against an allowed list, with patterns for names that change.
- Keep the parser fixtures.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

Confirmed that AssertLayout in tests/timewarp-state-packaging-tests/nupkg-content-tests.cs checks required entries and a few Blazor exclusions but accepts other extra files.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:26:18Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 0608437d-0aaa-489a-a2d1-96bbd2b2b447, max-turns 120, artifacts verdict.json — 2026-12-27T11:27:57Z

## Results

The packaging tests now check every file against the allowed paths for its package and report the package ID and unexpected path on failure. Only the Blazor module and Plus CSS bundle accept a variable ten-character SDK fingerprint. The required-file checks, manifest parser fixtures, source map checks and embedded symbol checks remain in place.

### How to validate

- Smoke — Run `./bin/dev build` and then `./bin/dev pack`.
- Expect — All seven packages pass. The regression fixture rejects an extra `lib/net11.0/debug.json` in Telemetry. The fingerprint fixture rejects a nested path and a module in the wrong package.
- `./bin/dev build` passed with zero warnings and errors after extracting PackageFiles and fixing identifier diagnostics.
- `./bin/dev pack` — `tests/timewarp-state-packaging-tests/nupkg-content-tests.cs` passed all six Fixie tests, including the parser fixtures.
- `./bin/dev pack` — `tests/timewarp-state-packaging-tests/package-files.cs` ran through the layout test on all seven packages. Both files belong to the Fixie project and have no standalone Jaribu guard.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failed and 4 warnings. No files changed.

### Review disposition

- Round 1, effort 2, roster `general`, reviewed at f28c9410c56cebca12513be5c4d49a555f475e83.
- Findings: 0 bugs, 0 suggestions, 0 nits. Disposition: `clean`.
- The goal restatement matches the task. No misread.
- The reviewer listed the entries of the seven packages in `artifacts/packages` and compared them with the allowed paths. No build, test or audit was run again.
- Review files: `review/review-framework.md` and `review/round-1/`.

## Review

- Round 1: Done
