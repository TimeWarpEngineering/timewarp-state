# Delete what TimeWarp.SourceGenerators beta.24 now does itself

## Description

Delete what TimeWarp.SourceGenerators beta.24 now does itself

TimeWarp.SourceGenerators 1.0.0-beta.24 made some code and configuration in the consuming repositories unnecessary. Delete what applies to this repository. This is the rest of timewarp-source-generators task 081, which Steven approved on 2026-12-26.

- **Attribute copies:** the package emits an internal `TypeStemIdentifierAttribute` itself. Delete this repository's own internal copies (`type-stem-identifier-attribute.cs`). Uses of the attribute stay. When a project that uses it does not run the analyzer package, say so in `work.md` before choosing another way.
- **TWA0055 exemptions:** `NavigationManager.NavigateToCore`, `NavigationManager.SetNavigationLockState` and the `System.IO.TextWriter` methods `Write`, `WriteLine`, `WriteAsync`, `WriteLineAsync` and `Flush` are exempt in the package. Remove them from `dotnet_diagnostic.TWA0055.exempt_methods` in `.editorconfig`, with the comments that explain them. Keep every other entry. Delete the key when nothing is left.
- **`excluded_files`:** the option of TW0001 and TW0007 no longer exists. Where a section still sets it, use `severity = none` for that rule in the section when a build shows that it is needed, or delete the section. Update the comment.

Do not change the public `TypeStemIdentifierAttribute` that timewarp-architecture ships. Change nothing else. Build and run the affected tests. No release.

- Repo change spec source-generators-beta24-cleanup sha256 ba679033b2395c76960d8ab04025fcf23b06626c7827f949eef6d5a2d60baa36
- Applicability when minted: needs the change: not (samples/05-persistence/wasm/sample-05-wasm/features/display-preferences/type-stem-identifier-attribute.cs is missing) at 00913347cbc0 (origin/HEAD)

Done when every condition below holds on the merged default branch:

- source/timewarp-amuru-tools/type-stem-identifier-attribute.cs is missing
- source/timewarp-amuru/type-stem-identifier-attribute.cs is missing
- source/timewarp-dev-tools-state/features/inspector/type-stem-identifier-attribute.cs is missing
- source/timewarp-flexbox/analysis/type-stem-identifier-attribute.cs is missing
- source/timewarp-jaribu-testing-platform/type-stem-identifier-attribute.cs is missing
- source/timewarp-jaribu/type-stem-identifier-attribute.cs is missing
- source/timewarp-mediator/type-stem-identifier-attribute.cs is missing
- source/timewarp-nuru/attributes/type-stem-identifier-attribute.cs is missing
- samples/05-persistence/wasm/sample-05-wasm/features/display-preferences/type-stem-identifier-attribute.cs is missing
- source/timewarp-state/attributes/type-stem-identifier-attribute.cs is missing
- source/timewarp-taratibu-routines/type-stem-identifier-attribute.cs is missing
- source/timewarp-taratibu/type-stem-identifier-attribute.cs is missing
- source/timewarp-terminal/type-stem-identifier-attribute.cs is missing
- .editorconfig lacks "NavigationManager.NavigateToCore"
- .editorconfig lacks "NavigationManager.SetNavigationLockState"
- .editorconfig lacks "System.IO.TextWriter.Write"
- .editorconfig lacks "TW0007.excluded_files"
- .editorconfig lacks "TW0001.excluded_files"

Recheck first: in the claimed worktree, test those conditions again before changing anything. When they all hold already, change no product file and write `No product change: already current under repo change spec source-generators-beta24-cleanup` under ## Results.

Release: none. This wave publishes no package: do not bump <Version> for this change, cut a release, or wait for a feed. The task walk's audit still runs; when it bumps a version that was already released (its released-version fix), commit that bump with this change. That bump is not a publish.

## Session

- Minted by ganda task wave run 20261228T062458Z-70035c
- Wave plan: no release
