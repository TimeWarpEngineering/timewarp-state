# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 13ead406ad816af57212e5ea6b744f663efab75a..b3b8f63a019507bea5e98f413c5a341b8b880b4b
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: claude.md:22

Opportunity (documentation drift caused by this change). claude.md lists `dotnet run --file ./scripts/test.cs` under "Run all tests using Fixie framework". Before this change the script built each suite itself; now it passes `--no-build` and relies on a Release build made by `dev test` or CI. Trigger (produced): an agent or person follows claude.md in a fresh task worktree, or after editing source. Impact: with no Release output there is no test assembly to run, and with older output the suites test the old binaries and can pass without covering the edit. Fix: change that line to `./bin/dev test`, which builds Release first; no code change is needed. Recurrence: naming only the dev command in claude.md leaves one documented entry point, and that one always builds.

## Reviewer notes

Reviewed the full diff (scripts/test.cs, pack, test and verify-samples commands, pr-pipeline.cs), the code it reaches (build-command.cs, e2e.cs, e2e-build.cs, timewarp-state.slnx, the test project files), the task spec, and the recorded results.

Suite discovery: ten test projects reference TimeWarp.Fixie and all ten are in the solution. Excluding packaging leaves the same nine suites the old script listed. Backslash paths in the solution file are normalised, and an empty result throws, so a run with no suites cannot pass.

Build reuse: the build filter includes every test project in Release. The end-to-end step runs `dotnet clean` with no configuration, before the packaging tests. That step is unchanged, and no configuration means Debug, so the Release output the packaging suite needs should remain. I read this from the code and did not run it.

Callers: ReleaseBuilt defaults to false, so standalone `dev test`, `dev pack` and `dev verify-samples` still build what they need. Only PrPipeline sets it to true, right after its Build step. The removed tool restore in test-command.cs is still done by scripts/test.cs.

Targeted check: `dotnet fixie timewarp-state-tests --configuration Release --no-build --tests <pattern>` for `*CaptureRenderCaller*` (5 passed) and `*WeakReferences*` (1 passed). Reason: these tests depend on inlining and garbage collection, which differ in Release.

Record: the results state plainly that the full suite is left to CI, so I raised no finding on it.

Conclusion: no bugs. One suggestion, M1, for the claude.md command this change made stale.
