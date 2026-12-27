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

## Results

The packaging tests now check every file against the allowed paths for its package and report the package ID and unexpected path on failure. Only the Blazor module and Plus CSS bundle accept a variable ten-character SDK fingerprint. The required-file checks, manifest parser fixtures, source map checks and embedded symbol checks remain in place.

### How to validate

- Smoke — Run `./bin/dev build` and then `./bin/dev pack`.
- Expect — All seven packages pass. The regression fixture rejects an extra `lib/net11.0/debug.json` in Telemetry. The fingerprint fixture rejects a nested path and a module in the wrong package.
- `./bin/dev build` passed with zero warnings and errors after extracting PackageFiles and fixing identifier diagnostics.
- `./bin/dev pack` — `tests/timewarp-state-packaging-tests/nupkg-content-tests.cs` passed all six Fixie tests, including the parser fixtures.
- `./bin/dev pack` — `tests/timewarp-state-packaging-tests/package-files.cs` ran through the layout test on all seven packages. Both files belong to the Fixie project and have no standalone Jaribu guard.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failed and 4 warnings. No files changed.
