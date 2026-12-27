## Session

- Implementation: Codex, task 225 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:38:15Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 476999dd-c883-4d70-930b-728e914f6ebf, max-turns 80, artifacts verdict.json — 2026-12-27T10:40:49Z

## Goal (implementer restatement)

Publish debug symbols, remove local paths, and pack only once
- **RR-delivery-02:** Debug symbols are built for every package and never published.
- **RR-delivery-04:** Stop creating packages on every build.
- **RR-delivery-09:** Keep local folder names out of the published packages.
- Embed the symbols in the DLLs and delete the separate symbol settings.
- Set `ContinuousIntegrationBuild` in `dev pack`, so no DLL contains a local folder name.
- Delete the automatic packing and its `=false` overrides.
**Done when:** the package test finds embedded symbols and no worktree path in every packed library DLL. That includes the three analyzer DLLs inside `TimeWarp.State`.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1

## Notes

The current pack command discovers seven packages. The review snapshot counted eight. The workflow upload, CI package ref and NuGet push still select only .nupkg files. The existing TimeWarp.State layout assertions require all three analyzer DLLs.

## Results

Library DLLs now carry their portable PDBs so consumers get symbols in the published NuGet packages. Only the explicit pack step creates packages, and it enables ContinuousIntegrationBuild to map local paths. The package test checks DLL bytes and reads the compressed symbol documents for every assembly, including the analyzers and source generator.

### How to validate

- Smoke — After updating the CLI, run `dotnet run --file tools/dev-cli/dev.cs -- self-install`. Passed.
- `./bin/dev build` passed with zero warnings and errors after correcting naming and comment diagnostics. Expect no packages in a fresh worktree. The feed directory was absent.
- `./bin/dev pack` ran `tests/timewarp-state-packaging-tests/nupkg-content-tests.cs` through Fixie. All four cases passed. Expect seven .nupkg files, no .snupkg files and ten DLLs with readable embedded symbols and no worktree path. Observed all ten, including the three under analyzers/dotnet/cs.
- `tests/timewarp-state-packaging-tests/global-usings.cs` compiled with the Fixie project. Neither file is a standalone Jaribu runfile.
- `ganda repo audit --fix` passed with 46 checks passed, zero failures and three warnings for build code style, PR OIDC scope and unmatched written paths.

### Review disposition

- Round 1 (effort 1, roster general, commit 196857ca): not final. One bug is open and one suggestion is wontfix.
- M1, bug, open: the DLLs in `TimeWarp.State.Blazor` and `TimeWarp.State.Plus` still contain the worktree path, inside the generated Razor sources embedded in their PDBs. The package test does not read those sources, so the "no worktree path" result above holds for eight of the ten DLLs.
- M2, suggestion, wontfix on this card: the SDK writes the worktree path into `build/<PackageId>.PackageAssets.json` in the same two packages. It is not a DLL, and beta.26 already shipped it. It needs its own card.
