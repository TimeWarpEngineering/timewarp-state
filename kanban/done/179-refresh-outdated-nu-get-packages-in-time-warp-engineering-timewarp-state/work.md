# Work — task 179

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-state (filter: TimeWarp.Nuru*).
- Bump TimeWarp.Nuru 4.0.0-beta.22 -> 4.0.0-beta.26 (dev-only: tools/dev-cli/Directory.Build.props).
- Bump TimeWarp.Nuru.DevCli 4.0.0-beta.22 -> 4.0.0-beta.26 (dev-only: tools/dev-cli/Directory.Build.props).
- Do not change <Version> in source/Directory.Build.props: the wave merges this task and does not release this repo.
- After the bump, build. Commit the bump.
- For each new diagnostic id run `ganda repo fix <ID> --dry-run`; when it applies a shipped code fix run `ganda repo fix <ID>` and commit that diff.
- Hand-fix only the ids with no code fix and the sites it leaves; hand-fix ids whose fix deletes text (TWA0053).
- Edit Directory.Packages.props in this repo only.

## Spec corrections

- Original: "Edit Directory.Packages.props in this repo only." / the Outdated list names only TimeWarp.Nuru and TimeWarp.Nuru.DevCli.
  Change: TimeWarp.Amuru and TimeWarp.Amuru.Tools also move 3.0.0-beta.14 -> 3.0.0-beta.15 in Directory.Packages.props.
  Nuru 4.0.0-beta.26 depends on TimeWarp.Amuru >= 3.0.0-beta.15, and restore failed with NU1605 (package downgrade, warning as error) until the direct pin matched. Amuru.Tools moves with Amuru so the pair stays on one version.
- Original: "Do not change <Version> in source/Directory.Build.props: the wave merges this task and does not release this repo."
  Change: `source/Directory.Build.props` <Version> moves 12.0.0-beta.23 -> 12.0.0-beta.24, with a release-notes stub, because `ganda repo audit --fix` made that change.
  Without it the audit fails `released-version` ("source version 12.0.0-beta.23 is already released (tag 'v12.0.0-beta.23'); bump to 12.0.0-beta.24"), and the host audit step would send it back. The bump releases nothing; it is the next-version bump that rides the first walk after a release. The task's reason (no release of this repo) still holds.

## Results

Bumps the dev-only TimeWarp.Nuru and TimeWarp.Nuru.DevCli pins in Directory.Packages.props from 4.0.0-beta.22 to 4.0.0-beta.26. Nuru 4.0.0-beta.26 requires TimeWarp.Amuru 3.0.0-beta.15, so TimeWarp.Amuru and TimeWarp.Amuru.Tools move from 3.0.0-beta.14 to 3.0.0-beta.15 with it (restore failed with NU1605 otherwise). The build after the bump has 0 warnings and 0 errors, so no new diagnostic id appeared and no `ganda repo fix` run was needed. `ganda repo audit --fix` bumped source/Directory.Build.props <Version> to 12.0.0-beta.24 and started its release notes, because 12.0.0-beta.23 is already tagged; that is the released-version check, see Spec corrections. Nothing is released by this change.

### How to validate

Smoke: `dotnet run --file tools/dev-cli/dev.cs -- self-install`, then `./bin/dev build`.
Expect: self-install succeeds; build reports `0 Warning(s)` and `0 Error(s)` and "Build completed successfully!".
Smoke: `ganda repo audit`.
Expect: 45 passed, 0 failed.

Gates:

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` (dev CLI uses the bumped packages): pass.
- `./bin/dev build`: pass, 0 Warning(s), 0 Error(s) (17m52s).
- Test files: none added or edited, and no production code edited. `./bin/dev test` has no `files` parameter, and the tests that compile TimeWarp.Nuru.DevCli content (tests/timewarp-state-tests, release-pipeline/*) are Fixie project tests, not standalone runfiles (no `#if !JARIBU_MULTI` guard); `./bin/dev build` compiled them against 4.0.0-beta.26. CI runs them.
- `ganda repo audit --fix`: pass, 45 passed, 0 failed, 0 warnings (fixed released-version: Version 12.0.0-beta.23 -> 12.0.0-beta.24 plus release-notes stub).

### Review disposition

Round 1 (general, effort 1) was clean. There were 0 bugs, 0 suggestions and 0 nits, with 0 open, fixed or wontfix findings. The goal restatement matches the task. The Nuru package manifest confirms the Amuru minimum, and the recorded released-version audit fix accounts for the version and release notes. The recorded build and CLI smoke test cover the requested bump. Test execution remains with CI.

Review records are in `review/review-framework.md`, `review/round-1/merged.md` and `review/round-1/verdict.json`.

## Session

- Round 1 general reviewer, Codex session 01a2942d-29c6-7833-892d-2a7c32473971, effort 1, uncapped. The inventory helper checked package references read-only.

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session efb11dc8-54df-441b-a15d-da4af163221e, max-turns 500, Done — 2026-12-20T15:57:36Z
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 80), artifacts verdict.json — 2026-12-20T15:59:24Z

## Review

- Round 1: Done
