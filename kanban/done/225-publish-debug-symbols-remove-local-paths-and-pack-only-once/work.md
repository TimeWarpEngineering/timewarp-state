## Session

- Implementation: Codex, task 225 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:38:15Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 476999dd-c883-4d70-930b-728e914f6ebf, max-turns 80, artifacts verdict.json — 2026-12-27T10:40:49Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T10:52:22Z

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

- Round 1 requested M1. The fix pass reproduced the failure and corrected it.
- Round 2: Done
## Notes

M1 fix pass — The first test scanned only raw DLL bytes and document names. It missed paths in two DLLs. With the new test, `dotnet tool run fixie timewarp-state-packaging-tests` failed on the original Blazor DLL at byte 103 of TimeWarpJavaScriptInterop_razor.decl.g.cs. Disabling EmbedUntrackedSources alone still failed because Roslyn embedded the generator output. CI builds of Blazor and Plus now compile Razor from intermediate files and omit untracked source text. This keeps Source Link and embedded symbols but removes generated source text from those symbols. Ordinary local builds retain their generator settings.

The current pack command discovers seven packages. The review snapshot counted eight. The workflow upload, CI package ref and NuGet push still select only .nupkg files. The existing TimeWarp.State layout assertions require all three analyzer DLLs.

## Results

Library DLLs carry embedded portable PDBs. Only the explicit pack step creates packages, and it enables ContinuousIntegrationBuild to map local paths. Blazor and Plus use file-based Razor compilation in CI to keep absolute paths in generated directives out of their symbols. The package test checks every DLL, its decompressed PDB, document names and individually compressed or plain embedded sources.

### How to validate

- Smoke — Run `./bin/dev build` then `./bin/dev pack`. Expect only pack to create packages. The initial clean build created no feed. The fix pass build passed with zero warnings and errors.
- `tests/timewarp-state-packaging-tests/nupkg-content-tests.cs` — All four Fixie cases passed through pack. Expect seven .nupkg files and no .snupkg files. Observed that set.
- `tests/timewarp-state-packaging-tests/package-symbols.cs` — The Fixie layout case checked ten DLLs including the three under analyzers/dotnet/cs. All had embedded symbols and no worktree path in the checked layers. A separate PDB check found Source Link URLs in all ten.
- `tests/timewarp-state-packaging-tests/global-usings.cs` — Compiled with the Fixie project. These files are not standalone Jaribu runfiles.
- `ganda repo audit --fix` passed with 45 checks passed, zero failures and four notices covering build code style, a separate live claim for task 223, OIDC scope and unmatched written paths.

### Review disposition

- Outcome: accepted-exceptions after two rounds, one general reviewer. Final counts: 0 open, 1 fixed (M1, bug), 1 wontfix (M2, suggestion). See `review/round-1/` and `review/round-2/`.
- M1, bug, fixed. The initial package test missed the nested paths in Blazor and Plus. Round 2 read the seven packed files and found no local path in any of the ten DLLs. The Razor components in both packages decompile to the same code as the default local build.
- M2, suggestion, wontfix on this card: the SDK writes the worktree path into `build/<PackageId>.PackageAssets.json` in the same two packages. It is not a DLL, and beta.26 already shipped it. It needs its own card.
