# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: dfc6eecc30e0f44d2424841d71b299bee215b3eb..2dcb12e21f3c74a1bf07cd8590355ca7a64eaff7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-state-blazor/tsconfig.json:8

Violation. The package still ships four .js.map files, but their sources no longer exist in the package. Trigger (produced): open browser dev tools on any app that uses the package. Each shipped .js file has a sourceMappingURL, and each map now lists ../../typescript/<name>.ts with no sourcesContent. From _content/TimeWarp.State/js/ that resolves to _content/typescript/<name>.ts, which is outside the package's base path and is not served. In beta.26 the maps pointed at ../typescript/<name>.ts, which the package did ship, so this change breaks them. Impact: stepping into the interop scripts can no longer show the TypeScript source, and the shipped maps are dead weight. Runtime behavior is not affected. Fix: add "inlineSources": true to compilerOptions and rebuild so the four tracked maps carry sourcesContent. The package still holds no .ts file. Recurrence: in the TimeWarp.State.Blazor case of nupkg-content-tests.cs, assert that every packed .js.map has a non-empty sourcesContent. Evidence: listed the entries of artifacts/packages/TimeWarp.State.Blazor.12.0.0-beta.27.nupkg and the cached beta.26 package, and searched the tracked maps for sourcesContent (0 matches).

### M2 — Severity: nit — Status: open

- Location: tests/timewarp-state-packaging-tests/nupkg-content-tests.cs:2

Opportunity. The Purpose region says the test fails when a required layout entry is missing. It now also fails when TimeWarp.State.Blazor contains a contentFiles/ entry or a .ts file, and neither Purpose nor Design says so or why. Trigger (produced): a reader or agent uses the regions as the statement of intent for this file. Impact: the reason for the two new assertions is recorded only in the task kitchen. Fix: extend Purpose to cover forbidden entries, and add one Design line saying that the Blazor package must not give consumers a tsconfig.json or ship TypeScript sources or declarations. Recurrence: none needed beyond the region itself.

## Reviewer notes

Reviewed the full branch diff against the task, the implementer's goal restatement and the recorded results.

Package content: `Content Update="tsconfig.json" Pack="false"` applies at evaluation time, so it no longer depends on a TypeScript SDK target name, and the old removal target is gone. The packed beta.27 file list confirms the task's done-when condition. The fingerprinted initializer, the other scripts and the DLL are still present.

TypeScript layout: the five sources moved with no content change, rootDir and include follow them, declarations are off, and wwwroot/types is deleted. No tracked file outside the kanban folder still refers to the old folders. The clean-protection target is still needed for wwwroot/js, and its comment was corrected.

Source maps: this is the one regression. The maps still ship, but the sources they name do not (M1).

Tests: the two new assertions check exactly the done-when condition and weaken nothing. The file's Purpose region was not updated (M2).

Recorded gates: build, pack with the packaging tests, audit and a browser smoke test are recorded and cover this change.

Screenshot: the page title matches the selected navigation item and the content, the count of 17 agrees with the recorded 3 to 10 to 17 run, and the button sits directly under the value it changes. The copy has older rough spots, such as literal backticks and 'Javascript' casing. This is a test-app page the change does not touch, so I raised no finding.
