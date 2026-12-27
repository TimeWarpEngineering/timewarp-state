## Session

- Implementation: 01a2b7c3-a5d9-7cd2-8b94-e2a1f0b83b18 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T13:54:57Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3bb5716a-36f8-4e84-ab3b-f7445699b3a4, max-turns 120, artifacts verdict.json — 2026-12-27T13:57:00Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T14:03:00Z

## Goal (implementer restatement)

Test or delete the test app pages that no test opens, and delete unused files.

- RR-consumers-04: Eight test app pages are opened by no test.
- Task 197 covers `ServerSidePersistenceTestPage`.
- Decide the other seven one by one.
- `should-render-test-page/` and `should-render-state-triggers-test-page/` — for render decisions, test either these pages or sample 06, and delete the other set.
- `ActiveActionsPage.razor` — delete unless someone uses it.
- `CustomInputExamplePage.razor` — delete unless someone uses it.
- `WasmWeatherForecastsPage.razor` — delete unless someone uses it.
- `ServicesPage.razor` — delete unless someone uses it.
- `features/clone-test/pages/ClonablePage.razor` — delete unless someone uses it.
- RR-consumers-05: Delete code and files that nothing uses.
- Delete the four analyzer fixtures.
- Delete the three unused types with their import.
- Delete the unread `UseHttp` property.
- Delete the old reports.
- Keep the JavaScript bridge in sample 03, the Bootstrap files and the documentation images.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

- M1 — Delete both imports left behind by the unused types and rebuild.
- M2 — Remove `analysis/` from the release guide example and keep `documentation/`.

## Review

- Round 1: M1 and M2 fixed in the second implementation pass.
- Round 2: Done
## Notes

The review used 3f8af2846. Task 197 already resolved RR-consumers-04 in `tests/test-app-end-to-end-tests/client-page-tests.cs`. Keep the six pages that file exercises.

| Page | Decision and assertion |
| --- | --- |
| ServerSidePersistenceTestPage | Keep. Reload preserves counters and a new tab separates session state. |
| ActiveActionsPage | Keep. The running action becomes active and then inactive. |
| CustomInputExamplePage | Keep. Blurring Amount binds 27. |
| ClonablePage | Keep. The custom clone produces count 43. |
| WasmWeatherForecastsPage | Keep. Weather rows load in WebAssembly. |
| ServicesPage | Keep. The service list contains TimeWarp.State.IStore. |
| should-render-test-page | Already deleted. Sample 06 checks equal text with a new wrapper. |
| should-render-state-triggers-test-page | Already deleted. Sample 06 checks that unrelated beats skip the count-only view. |

Commit 5ae32bfa removed the server project's UseHttp default. The runtime environment setting still selects the E2E scheme. Searches outside kanban found no consumers of the four ANALYZER_TEST fixtures, InputColor, PurpleCounter, BasicObjectWithIgnore or the two reports under analysis. InputColor was the only member of the imported Color.Components namespace. Neither deleted component had a route or a rendering parent.

## Results

Removed four disabled analyzer fixtures, the unused InputColor and PurpleCounter components, their unused imports, BasicObjectWithIgnore and two obsolete analysis reports. Updated the release guide to use the existing `documentation/` folder as its example. Kept the six routes exercised by the existing browser tests. Sample 06 already covers both render decisions, and the duplicate pages and unused UseHttp project property were already gone.

### Review

- Round 1, effort 2, roster general: 0 bugs, 0 suggestions, 2 nits fixed. M1 removed the unused System.Text.RegularExpressions and System.Runtime.Serialization imports. M2 removed the obsolete `analysis/` example from `documentation/dev-ops/releasing.md`.
- Round 2, effort 1, roster general: reviewed the fix commit fa7e1ee0. M1 and M2 confirmed fixed, no new findings.
- Disposition: clean. Final counts: 0 open, 2 nits fixed, 0 wontfix.
- Files: `review/review-framework.md`, `review/round-1/` and `review/round-2/`.

### How to validate

- Smoke — Start `./bin/dev run --http -- --no-build --configuration Release --urls http://127.0.0.1:5231`, open `/ServerSidePersistenceTestPage` in a fresh browser, increment Purple once and reload.
- Expect — The interactive server page shows Purple 6 and Blue 2. Verified with Playwright CLI in the [reload screenshot](evidence/server-side-persistence-test-page.png) and [evidence index](evidence/readme.md).
- `./bin/dev build` passed with zero warnings and zero errors on both the initial and fixed trees.
- `tests/test-app-end-to-end-tests/client-page-tests.cs` is an existing MSTest file without a Jaribu runfile guard. `./bin/dev e2e --skip-setup` passed all 20 Chromium tests with none skipped, including the six pages and sample 06. The fix pass reran the seven tests in this file with `VSTestTestCaseFilter='FullyQualifiedName~ClientPageTests' ./bin/dev e2e --skip-setup`. All seven passed with none skipped.
- `ganda repo audit --fix` reported 45 passes and four warnings initially. The fix pass reported 44 passes, zero failures and five warnings, including an informational entry for the separate live task 232 alongside build code style, CI coverage, pull request OIDC permissions and written paths.
