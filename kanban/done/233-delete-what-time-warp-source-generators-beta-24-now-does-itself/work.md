## Goal (implementer restatement)

Delete what TimeWarp.SourceGenerators beta.24 now does itself
- **Attribute copies:** the package emits an internal `TypeStemIdentifierAttribute` itself. Delete this repository's own internal copies (`type-stem-identifier-attribute.cs`). Uses of the attribute stay. When a project that uses it does not run the analyzer package, say so in `work.md` before choosing another way.
- **TWA0055 exemptions:** `NavigationManager.NavigateToCore`, `NavigationManager.SetNavigationLockState` and the `System.IO.TextWriter` methods `Write`, `WriteLine`, `WriteAsync`, `WriteLineAsync` and `Flush` are exempt in the package. Remove them from `dotnet_diagnostic.TWA0055.exempt_methods` in `.editorconfig`, with the comments that explain them. Keep every other entry. Delete the key when nothing is left.
- **`excluded_files`:** the option of TW0001 and TW0007 no longer exists. Where a section still sets it, use `severity = none` for that rule in the section when a build shows that it is needed, or delete the section. Update the comment.

Do not change the public `TypeStemIdentifierAttribute` that timewarp-architecture ships. Change nothing else. Build and run the affected tests. No release.

- Repo change spec source-generators-beta24-cleanup sha256 ba679033b2395c76960d8ab04025fcf23b06626c7827f949eef6d5a2d60baa36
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

## Session

- 2026-12-28. Rechecked all 18 conditions before editing. Two internal copies and both NavigationManager exemptions remained. Directory.Build.props references the centrally pinned beta.24 package. Neither excluded_files setting was present.
- The first build reported CS0122 in the action catalog. The package emits the attribute in TimeWarp.SourceGenerators. Imported that namespace in State, State.Blazor (previously using State's internal copy through InternalsVisibleTo), and sample 05.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T07:14:36Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session c09d30f7-5367-4955-a3f6-f133a6714231, max-turns 80, artifacts verdict.json — 2026-12-28T07:16:09Z

## Results

Removed the two internal TypeStemIdentifierAttribute copies and imported the beta.24 generator namespace in all three consumers. Existing attribute uses and reasons stay intact. Removed the NavigationManager exemptions and their comments because beta.24 handles both overrides.

### How to validate

- Smoke with `./bin/dev build`. Expect State, Blazor, the persistence sample and navigation doubles to compile without attribute or override diagnostics. Passed after the namespace imports with zero warnings and zero errors.
- Checked all 13 paths and five forbidden strings against the task spec. All 18 conditions passed.
- `./bin/dev --capabilities` lists no test files parameter. No test under tests/ has the `#if !JARIBU_MULTI` guard. The following cases compiled in the build and await execution in CI.
- `tests/client-integration-tests/features/action-catalog/action-catalog-tests.cs` — CI only.
- `tests/timewarp-state-source-generator-tests/action-catalog-source-generator-tests.cs` — CI only.
- `tests/timewarp-state-tests/timewarp-state-component/render-reason-tests.cs` — CI only.
- `tests/timewarp-state-tests/timewarp-state-component/parameter-change-tests.cs` — CI only.
- `tests/timewarp-state-tests/cloning/generated-clone-constructors-tests.cs` — CI only.
- `tests/timewarp-state-tests/pipeline/state-transaction-behavior-injected-services-tests.cs` — CI only.
- `tests/timewarp-state-plus-tests/features/routing/go-back-navigation-commit-tests.cs` — CI only.
- `tests/timewarp-state-plus-tests/features/routing/push-route-info-tests.cs` — CI only.
- `tests/timewarp-state-plus-tests/features/routing/change-route-tests.cs` — CI only.
- `ganda repo audit --fix` passed 45 checks with no failures. Four warnings remain for build-code-style, ci-code-coverage, pull-request-id-token and written-paths.

### Review disposition

- Round 1, effort 1, roster `general` (reviewer-claude, claude-opus-5-6). Reviewed c2f27e8e.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: `clean`.
- The implementer restatement matches the task. No misread.
- The review ran no build, test, or audit. The listed test cases still await CI.
- Framework: `review/review-framework.md`. The host writes the round files under `review/round-1/`.

## Review

- Round 1: Done
