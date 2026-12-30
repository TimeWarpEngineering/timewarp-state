## Session

- Implementation: Codex 2026-12-30
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T17:30:29Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8e366467-4777-4f0c-8d44-7efdef6fdab4, max-turns 120, artifacts verdict.json — 2026-12-30T17:33:14Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T17:46:17Z

## Goal (implementer restatement)

Find out what it takes to use TimeWarp.State with NetWasm.UI
This is an investigation with a small working sample. It ends in a written answer, not in a shipped package.
- Say what stops the core and TimeWarp.Mediator from building for `net10.0-netwasm`: C# or library features that need .NET 11, and anything else the build reports.
- List what the core, the mediator and their generated code do at run time that NetWasm does not support, with the file for each. Run the code in a browser; a successful build does not prove it works.
- Build a small sample: one state, two actions (one of them async), and two NetWasm.UI components that read different values of that state. Use local builds; do not publish packages.
- Try at least two ways to connect a state to signals, for example one signal per state type, and a generated signal or computed value per property. Show which components update after an action in each.
- Check that cloning a state, rolling back after an exception, and the pipeline behaviors still work in the sample.
- Go through State.Plus, the DevTools and telemetry, and mark each feature as works, needs a port, or not needed because NetWasm.UI has it (routing, for example).
- Measure the download size of the sample with and without TimeWarp.State.
- Write the answer in `report/`: what has to change in which repository, how large each piece is, the risks, and one recommendation (go, wait, or no).
Done when: the sample runs in a browser from a documented command, and the report lists the follow-up cards we would file if the answer is go.
- Keep the sample out of the shipped packages and out of the normal build.
- Do not change the public API or the target frameworks of the packages in this task. Say in the report what would have to change.
- Pin the NetWasm.UI and NetWasm.Sdk versions used. NetWasm.UI is at 0.x and its API may still change.
- Record the license terms in the report. NetWasm.UI is MIT. The NetWasm compiler and tools use the NetWasm Community License, which is free only below a company size and revenue limit. That matters for people who use our packages.

## Results

The NetWasm.UI sample runs the local State core, generated clones and Mediator pipeline in Chromium. A failed async save restored the original instance. Property signals skipped the unchanged panel and the State build added 270,619 uncompressed bytes with runtime type names disabled. Enabling names added 15,389 bytes to the State module. Normal sample verification excludes the opt-in experiment. The [report](report/analysis.md) recommends a limited pilot and lists the startup, packaging and licensing work before adoption. See the [browser evidence](evidence/index.png) and [capture notes](evidence/readme.md).

### How to validate

- Smoke — Run `./samples/netwasm/run.sh`, open http://127.0.0.1:8188/ and click Increment, Save async and Reject save in order, waiting for each to finish.
- Expect — Two clone confirmations followed by Rollback verified. Values finish at 1/1. Whole-state reads finish at 3/3 and property reads at 2/2. Repeat with `baseline` for the UI control and `diagnostics` for the five startup failures.
- `./bin/dev build` passed with zero warnings and errors. The sample is outside the solution.
- Playwright Chromium exercised both Release builds and confirmed the read counts and rollback. The diagnostics build reported NW1019 for the two dynamic attribute lookups and reproduced all five startup failures in Chromium.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed after adapting the release workflow to the audit-required Nuru.DevCli beta.35 version service and typed CI lookup. The linked release guard also needed TimeWarp.Terminal in the tests project. The build result above includes these fixes.
- `./bin/dev check-version --package 'invalid/package'` rejected the invalid id with exit 1 as expected. No release was attempted.
- `tests/timewarp-state-tests/release-pipeline/artifact-source-walk-tests.cs` has no standalone JARIBU_MULTI guard. The fix pass ran all seven artifact source walk cases successfully via the unit runner.
- `dotnet publish probe.csproj -c Release` passed for state, baseline and diagnostics with the sample script's mode flags. After centralizing package versions the three WebAssembly modules matched the browser-tested binaries byte for byte.
- `dotnet run --file scripts/test.cs` passed all nine Fixie suites with 740 passed and two skipped SkipExample cases.
- `tests/timewarp-state-tests/packaging/sample-inputs-tests.cs` has no standalone JARIBU_MULTI guard. All five cases passed in the Fixie run, including the new discovery test.
- `./bin/dev verify-samples` passed with 12 source projects and two packaged projects, including trimmed publish and Chromium smoke checks. The log contained no NetWasm project.
- In `samples/netwasm`, `dotnet publish probe.csproj -c Release -p:Baseline=false -p:Diagnostics=false -p:NetWasmTypeNames=true -o bin/names-state` passed. Repeat with `-p:Baseline=true` and `-o bin/names-baseline`. Both passed. Compare `browser/Probe.wasm` sizes against the original sites as documented in the report.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failed and 7 warnings.

### Review disposition

Clean after two rounds with one general reviewer (round 1 budget and round 2 effort 2 are in `review/review-framework.md`). Final counts are 0 open, 5 fixed (1 bug, 2 suggestions, 2 nits) and 0 wontfix. Round 2 raised no new findings. See `review/round-1/merged.md` and `review/round-2/merged.md`.

## Fix pass

- M1 and M2. Filter relative sample paths before building and smoke testing. Reinstalled the CLI, rebuilt and ran the unit and sample checks above.
- M3. Documented stable names for persistence, exceptions, telemetry and DevTools and measured both modules with names enabled.
- M4. Simplified the PR step result to a boolean while retaining individual failure messages.
- M5. Linked the experiment and its licensing prerequisite from the sample index.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Done
