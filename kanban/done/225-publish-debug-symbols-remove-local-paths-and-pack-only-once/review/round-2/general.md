# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 196857ca1fa7252d8485b6df47638cbd60ffe8a7..c417c2d8ba90cf94aef4e7d20f6d5b11c5bd7639
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-state-packaging-tests/nupkg-content-tests.cs:192

Violation, now fixed. TimeWarp.State.Blazor.dll and timewarp-state-plus.dll held the worktree path in generated Razor sources embedded in their PDBs, and the package test did not read that layer. Fix in 82f6cde6: when ContinuousIntegrationBuild is true, both projects set UseRazorSourceGenerator=false and EmbedUntrackedSources=false. The test moved to package-symbols.cs and now also checks the decompressed PDB and every embedded source. Targeted check 1: a read-only Python scan of artifacts/packages/*.nupkg, run to confirm the nested layers are clean. It found no local path in any of the ten DLLs. Targeted check 2: an ilspycmd comparison of the packed Blazor and Plus DLLs with the default local build in the sample output, run because the fix changes how shipped components are compiled. The component code is the same. work.md records that the new test failed on the original Blazor DLL before the fix.

### M2 — Severity: suggestion — Status: wontfix

- Location: tools/dev-cli/endpoints/pack-command.cs:89

Opportunity. The Blazor and Plus packages still expose the worktree path outside their DLLs. Trigger (produced): build/TimeWarp.State.Blazor.PackageAssets.json and build/TimeWarp.State.Plus.PackageAssets.json in the current pack output hold absolute paths written by the .NET SDK. Impact: a developer's folder name stays public in two packages. Fix: in a separate card, rewrite those fields after the SDK generates the manifest, or raise it with the SDK, after checking how consumers use ContentRoot. Recurrence: have the package test scan every package entry for the repo root. Rationale for wontfix: the card's fix and Done when cover DLLs only, its constraint says to change only what it names, and beta.26 already shipped the path. No card for it was found on this branch's board.

## Reviewer notes

Reviewed the fix delta since round 1 (196857ca..c417c2d8): the CI-only Razor settings in the Blazor and Plus projects, the new package-symbols.cs, the simplified nupkg-content-tests.cs and the updated work.md record. M1 is fixed: a scan of the seven recorded packages found embedded symbols, Source Link and no local path in all ten DLLs, including inside embedded sources. The test's payload reader matches the portable PDB format: a size followed by deflated data, with zero meaning uncompressed. The move to file-based Razor compilation was the main risk, because the shipped DLLs are now compiled differently from the ones the other tests run against. Decompiled code for both packages matches the default local build from the same product source, apart from member order, version and commit metadata, generated name hashes and doc comments shown by the decompiler. The Plus scoped CSS bundle is still packed under the same fingerprint as beta.26. M2 is still present and stays wontfix, because it is outside this card's DLL scope. The recorded build, pack, package test and audit results cover the change. The restated goal matches the task, so there is no misread to record. No new findings.
