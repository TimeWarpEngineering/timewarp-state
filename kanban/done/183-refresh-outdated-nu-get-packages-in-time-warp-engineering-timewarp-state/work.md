# Work — task 183

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-state (filter TimeWarp*).
- TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only).
- TimeWarp.Mediator 15.0.0-beta.12 -> 15.0.0-beta.13 (library).
- TimeWarp.Mediator.Generators 15.0.0-beta.12 -> 15.0.0-beta.13 (dev-only).
- TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only).
- TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9 (dev-only, tools/dev-cli).
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build; commit the bump; for each new diagnostic id run `ganda repo fix <ID> --dry-run`, apply shipped code fixes, hand-fix the rest (never name an id whose fix deletes text, e.g. TWA0053).
- Edit Directory.Packages.props in this repo only.
- Set <Version> in source/Directory.Build.props from 12.0.0-beta.24 to 12.0.0-beta.25.

## Review

- Round 1: Done

## Notes

- The bump brought one new diagnostic class: TimeWarp.SourceGenerators 1.0.0-beta.23 widens TWA0023 (type-stem identifiers) to lambda parameters, foreach variables, and method parameters. The first build failed with 168 unique TWA0023 sites; later layers (projects that depend on the first ones, plus the dev-cli runfile) surfaced more, 461 in total across 108 files.
- `ganda repo fix TWA0023 --dry-run` reported `no code fix in the project's analyzer packages`, so every site was hand-fixed. No other diagnostic id appeared.
- The fix was a semantic rename (Roslyn `Renamer.RenameSymbolAsync` per declaration, from a throwaway runfile under /tmp, not committed), so string literals, emitted generator text, and comments were not touched. Each identifier was renamed to the analyzer's type stem (`parameter` -> `parameterSymbol`, `symbolContext` -> `symbolAnalysisContext`, `fact` -> `actionFact`), with a prefix where a role word added meaning (`constructorMethodSymbol`, `candidateLocation`, `interfaceNamedTypeSymbol`). No public signature in `source/` was renamed; the renames are locals, lambda parameters, and private/internal method parameters.
- No suppression was added.

## Results

Refreshed the TimeWarp* NuGet pins in `Directory.Packages.props`: TimeWarp.Build.Tasks 2.0.1-beta.4, TimeWarp.Mediator and TimeWarp.Mediator.Generators 15.0.0-beta.13, TimeWarp.SourceGenerators 1.0.0-beta.23, and TimeWarp.Terminal 2.0.0-beta.9 (dev-only pins bumped in the same change so one release carries them). Set `<Version>` in `source/Directory.Build.props` to 12.0.0-beta.25. TimeWarp.SourceGenerators 1.0.0-beta.23 extends TWA0023 (type-stem identifiers) to lambda, foreach, and method parameters; `ganda repo fix TWA0023` has no code fix for it, so all sites across source, samples, tests, and tools/dev-cli were renamed by hand with a semantic (Roslyn) rename. Generated output, analyzer messages, and public APIs do not change.

### How to validate

Smoke:
- `./bin/dev build`
- `dotnet build tools/dev-cli/dev.cs`
- `ganda repo fix TWA0023 --dry-run`

Expect:
- The build succeeds with 0 warnings and 0 errors.
- The dev-cli runfile builds.
- The dry run reports `0 remain` for TWA0023.
- CI `./bin/dev test` passes. Generator golden-parity and snapshot tests are unchanged because no string literal or emitted text was renamed.

### Gates

- `./bin/dev build`: passed, 0 warnings, 0 errors (final tree).
- `dotnet build tools/dev-cli/dev.cs`: passed; `dev self-install` reinstalled ./bin/dev after the dev-cli renames.
- `ganda repo fix TWA0023 --dry-run`: no code fix shipped; 0 remain after the hand fix.
- Test files: the edited test files (tests/timewarp-state-tests, timewarp-state-source-generator-tests, timewarp-state-devtools-tests, timewarp-state-telemetry-tests, timewarp-state-plus-tests, timewarp-state-packaging-tests, client-integration-tests, timewarp-state-devtools-isolation-tests, test-app) are project tests, not standalone runfiles (no `#if !JARIBU_MULTI` guard), and `./bin/dev test` takes no files parameter, so CI runs them.
- `ganda repo audit --fix`: pass, 45 passed, 0 failed, 0 warnings; --fix changed no files.

### Review

Round 1, effort 3, roster general. No findings. Disposition: clean (0 open, 0 fixed, 0 wontfix). The implementer restatement matches the task. Framework: `review/review-framework.md`. The host renders `review/round-1/` from the review answer.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session b5f82a17-0a98-4337-87ab-36ec2af1653c, max-turns 500, Done — 2026-12-21T18:48:32Z
- Review oracle: round 1, effort 3, roster general, Grok, 2026-12-22. Disposition clean. No findings.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a299ef-8f6c-73f2-89fb-d5a4a1365638, max-turns 200, artifacts verdict.json — 2026-12-21T18:57:42Z
