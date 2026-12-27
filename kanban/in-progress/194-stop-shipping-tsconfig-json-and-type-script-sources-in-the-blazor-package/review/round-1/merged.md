# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: dfc6eecc30e0f44d2424841d71b299bee215b3eb..2dcb12e21f3c74a1bf07cd8590355ca7a64eaff7
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state-blazor/tsconfig.json:8

Violation. The package still ships four .js.map files, but their sources no longer exist in the package. Trigger (produced): open browser dev tools on any app that uses the package. Each shipped .js file has a sourceMappingURL, and each map now lists ../../typescript/<name>.ts with no sourcesContent. From _content/TimeWarp.State/js/ that resolves to _content/typescript/<name>.ts, which is outside the package's base path and is not served. In beta.26 the maps pointed at ../typescript/<name>.ts, which the package did ship, so this change breaks them. Impact: stepping into the interop scripts can no longer show the TypeScript source, and the shipped maps are dead weight. Runtime behavior is not affected. Fix: add "inlineSources": true to compilerOptions and rebuild so the four tracked maps carry sourcesContent. The package still holds no .ts file. Recurrence: in the TimeWarp.State.Blazor case of nupkg-content-tests.cs, assert that every packed .js.map has a non-empty sourcesContent. Evidence: listed the entries of artifacts/packages/TimeWarp.State.Blazor.12.0.0-beta.27.nupkg and the cached beta.26 package, and searched the tracked maps for sourcesContent (0 matches).

### M2 — Severity: nit — Status: open

- Axis: general
- Location: tests/timewarp-state-packaging-tests/nupkg-content-tests.cs:2

Opportunity. The Purpose region says the test fails when a required layout entry is missing. It now also fails when TimeWarp.State.Blazor contains a contentFiles/ entry or a .ts file, and neither Purpose nor Design says so or why. Trigger (produced): a reader or agent uses the regions as the statement of intent for this file. Impact: the reason for the two new assertions is recorded only in the task kitchen. Fix: extend Purpose to cover forbidden entries, and add one Design line saying that the Blazor package must not give consumers a tsconfig.json or ship TypeScript sources or declarations. Recurrence: none needed beyond the region itself.

## Evidence

- timewarp-state.png

## Reviewer summary

Round 1 reviewed commit 2dcb12e2. The change does what the task asks. The implementer's packed TimeWarp.State.Blazor beta.27 has no contentFiles/ entry, no tsconfig.json and no .ts file. The runtime JavaScript is unchanged, and the packaging test now guards the layout. The implementer's goal restatement matches the task, so there is no misread to record.

Two findings are open:
- M1 (bug, affects debugging only): the package still ships four source maps, but they now point at TypeScript files it no longer contains. In beta.26 those links resolved. Setting `inlineSources` in tsconfig.json fixes it without shipping a .ts file.
- M2 (nit): the packaging test's Purpose region does not mention the new forbidden-entry checks.

I ran no build, test, pack or audit. I relied on the recorded results: build, pack with four packaging tests, audit, and a Playwright smoke test. I also listed the contents of the package already in artifacts/packages and compared it with beta.19 to beta.26 in the local NuGet cache. The branch is 75 commits behind master, and a trial merge had no conflicts.

I edited no kitchen files. There is no disposition to record in Results until the two findings are closed.

Follow-up outside this repo: drop the tsconfig workaround in timewarp-architecture once a corrected package is published.

## Reviewer detail

fix pass needed for open findings M1, M2
