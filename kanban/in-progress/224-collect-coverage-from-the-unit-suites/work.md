## Goal (implementer restatement)

- Collect coverage from the unit suites.
- Depends on 223.
- CI collects code coverage from the unit suites.
- RR-delivery-06: The coverage report covers only the tests themselves.
- The collector sees only the end-to-end test assembly today, so the report says nothing about the product. Collect from the suites of task 223 instead.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.
- M1 — Include `timewarp-state-plus.dll` and verify that the `timewarp-state-plus-tests` report contains the `timewarp-state-plus` package with covered lines.
- M2 — Pass the project through WithTarget, keep the launch-profile arguments working, and compile test.cs, e2e.cs with its included files, build.cs, clean.cs, package.cs and run-test-app.cs against Amuru beta.19.
- CI run 52102635357 — fix TestPersistence failing to find purple-state-guid in the new WebAssembly tab.

## Session

Confirmed task 223 merged in #747. The e2e collector still sets IncludeTestAssembly=true and the workflow uploads artifacts/coverage.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:06:29Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session c486b86d-8866-4c26-a36a-8243d0196a96, max-turns 80, artifacts verdict.json — 2026-12-27T11:08:42Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:14:47Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:21:12Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:51:31Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T13:09:22Z

## Results

CI now collects Cobertura reports from the nine Fixie unit suites against the existing Release build. The collector follows child processes and filters to product assemblies. The runner rejects missing reports and runs with zero product lines covered. Playwright no longer collects coverage or resets the upload directory. Standalone unit runs keep their existing behavior unless coverage is enabled.

- Merged origin/master (2026-12-27): kept task 228's deletion of scripts/build.cs and scripts/run-test-app.cs and its `DotNet.Builder` calls in e2e-command.cs and test-command.cs, which replace this branch's equivalent Amuru beta.19 fixes; the coverage changes are unchanged. `./bin/dev build` passed with zero warnings, timewarp-state-tests passed 192 (1 skipped) and timewarp-state-plus-tests passed 70, both with product lines covered.

### Review

- Round 1, effort 1, roster `general`: 1 bug open (M1), 0 suggestions, 0 nits. Fixed in pass 2.
- M1: `scripts/coverage.xml` now matches `timewarp-state-plus.dll` without changing its assembly name.
- Round 2, effort 1, roster `general`: M1 confirmed fixed. 1 new bug open (M2), 0 suggestions, 0 nits. Fixed in pass 3.
- M2: `scripts/run-test-app.cs:49` does not compile with Amuru beta.19 (CS1061, `DotNetRunBuilder` has no `WithProject`). Pass 3 uses RunTarget.Project and WithLaunchProfile. Rebuilding all six runfiles also exposed CS1503 in scripts/build.cs, fixed with Verbosity.Minimal.
- Round 3, effort 1, roster `general`: M2 confirmed fixed, no new findings.
- Round 4, effort 1, roster `general`: reviewed the TestPersistence wait added after CI run 52102635357. No new findings. The Playwright CI job has not run on this fix yet.
- Round 5, effort 1, roster `general`: reviewed the merge of origin/master (`892e15a7`) and the record after it. No new findings. [CI run 52112703602](https://github.com/TimeWarpEngineering/timewarp-state/actions/runs/52112703602) on `ada99c7a` passed all 20 browser tests, which closes the round 4 gap, and uploaded nine unit suite reports that list only product packages. Its client integration report covers 988 lines in State, State.Blazor and Plus, not the 675 recorded below.
- Disposition: `clean` after 5 rounds. Final counts: 2 bugs fixed (M1, M2), 0 open, 0 wontfix.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`, `review/round-3/`, `review/round-4/`, `review/round-5/`.

### How to validate

#### Resume after merging master

- The product changes are already on [PR #749](https://github.com/TimeWarpEngineering/timewarp-state/pull/749) at `892e15a7`. The two newer commits on master touch only kanban files. No further product edits were needed.
- The merged build and suite results are recorded above. The changed Playwright file remains a CI-only MSTest class.
- Smoke — inspect the Cobertura packages and `lines-covered` in `artifacts/coverage`. Expect product assemblies with hits and no test assemblies. Verified State (1,056), Plus (1,290), telemetry (259) and client integration (675) covered lines across each report’s product packages.
- `ganda repo audit --fix` passed 44 checks with zero failures and five warnings. The coverage warning looks for MTP and misses the Fixie wrapper. No files changed.

#### Fix pass 4

- [CI run 52102635357](https://github.com/TimeWarpEngineering/timewarp-state/actions/runs/52102635357/job/161109097876) failed only TestPersistence at line 96. The new WebAssembly tab missed the five-second assertion window, but the snapshot showed the expected GUID and counts. The new tab now waits for the same storage-dependent element as the reload before checking its value.
- `./bin/dev build` passed with zero warnings and errors after moving the comment to Design and adding the Locator suffix to resolve TWA0053 and TWA0023.
- `tests/test-app-end-to-end-tests/persistence-test-page-tests.cs` is an MSTest class without a `#if !JARIBU_MULTI` guard. CI runs it.
- Smoke — run TestPersistence in the Playwright CI job. Expect the reloaded page to retain both counters and the new tab to retain only purple, with a fresh blue GUID and count 2.
- `ganda repo audit --fix` passed 44 checks with zero failures and five warnings (build-code-style, ci-code-coverage, kanban-landed, pull-request-id-token, written-paths).

#### Fix pass 3

- `./bin/dev build` passed with zero warnings and errors.
- Smoke — rebuilt each runfile serially. All six compiler logs reference both TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.19. These scripts have no JARIBU_MULTI guard. CI runs the suites.
- `dotnet build scripts/run-test-app.cs --no-incremental -v:normal` passed.
- `dotnet build scripts/test.cs --no-incremental -v:normal` passed.
- `dotnet build scripts/e2e.cs --no-incremental -v:normal` passed with e2e-build.cs, e2e-dev-certs.cs, e2e-sut-host.cs and e2e-tests.cs.
- `dotnet build scripts/build.cs --no-incremental -v:normal` passed after replacing the string verbosity argument with the enum.
- `dotnet build scripts/clean.cs --no-incremental -v:normal` passed.
- `dotnet build scripts/package.cs --no-incremental -v:normal` passed.
- Smoke — `dotnet run --file ./scripts/run-test-app.cs`. Expect the http profile in Development. Confirmed HTTP 200 at http://localhost:5058/ and stopped the app.
- `ganda repo audit --fix` passed 45 checks with zero failures and four warnings (build-code-style, ci-code-coverage, pull-request-id-token, written-paths).

#### Fix pass 2

- Fix pass 2 — `./bin/dev build` passed with zero warnings and errors.
- Smoke — `dotnet tool run dotnet-coverage -- collect --settings scripts/coverage.xml --output-format cobertura --output artifacts/coverage/timewarp-state-plus-tests.cobertura.xml dotnet tool run fixie -- timewarp-state-plus-tests --configuration Release --no-build` passed 72 tests with 1 skipped.
- Expect the `timewarp-state-plus` package to have covered lines. Parsed the Cobertura XML and confirmed 554 distinct source lines with hits in that package (65.84% line coverage).

- The first `ganda repo audit --fix` updated package pins and failed verify-build. Amuru beta.19 requires `WithTarget(RunTarget.File(...))` and a numeric workflow run ID. After adapting those calls, `dotnet run --file tools/dev-cli/dev.cs -- self-install` and `./bin/dev build` passed with zero build warnings or errors.
- `./bin/dev test --help` and `./bin/dev e2e --help` passed. No test file references TestCommand, E2eCommand or CiArtifactService.
- Final `ganda repo audit --fix` passed 45 checks with zero failures and four warnings (build-code-style, ci-code-coverage, pull-request-id-token, written-paths). The coverage check still misses the Fixie wrapper.

#### Initial implementation

- `./bin/dev build` passed with zero warnings and errors.
- `dotnet run --file scripts/test.cs -- --help` passed after moving a comment into Design to fix TWA0053.
- `dotnet run --file scripts/e2e.cs -- --help` passed, including scripts/e2e-tests.cs. These are runners without a JARIBU_MULTI guard. No standalone test file changed.
- Smoke — `dotnet tool restore` passed. Run `dotnet tool run dotnet-coverage -- collect --settings scripts/coverage.xml --output-format cobertura --output artifacts/coverage/<suite>.cobertura.xml dotnet tool run fixie -- <suite> --configuration Release --no-build` for each selected suite.
- timewarp-state-telemetry-tests passed 26 tests and covered 259 product lines.
- test-app-architecture-tests passed 7 tests with 1 skipped and covered 183 product lines.
- Smoke — ran `COLLECT_UNIT_COVERAGE=true dotnet run --file scripts/test.cs --no-build` with a temporary dotnet wrapper stopping the second collection with exit 42. Client integration passed 74 tests with 1 skipped. Its report contains TimeWarp.State and TimeWarp.State.Blazor. The runner propagated the injected failure with a nonzero exit.
- Expect the full CI pipeline to upload one XML file per unit suite under the coverage artifact, with no test assemblies. The full suite and Playwright run are left to CI.
- `ganda repo audit --fix` passed 44 checks with zero failures and five warnings (build-code-style, ci-code-coverage, kanban-landed, pull-request-id-token, written-paths). The coverage check looked for an MTP invocation and did not recognize the Fixie wrapper. The three smoke reports above verified product hits.

## Review

- Round 1: Blocked — open M1
- Round 2: Blocked — open M2
- Round 3: Done
- Round 4: Done
- Round 5: Done
