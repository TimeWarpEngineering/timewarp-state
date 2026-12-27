# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 196857ca1fa7252d8485b6df47638cbd60ffe8a7..c417c2d8ba90cf94aef4e7d20f6d5b11c5bd7639
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 1 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-state-packaging-tests/nupkg-content-tests.cs:192

Violation, now fixed. TimeWarp.State.Blazor.dll and timewarp-state-plus.dll held the worktree path in generated Razor sources embedded in their PDBs, and the package test did not read that layer. Fix in 82f6cde6: when ContinuousIntegrationBuild is true, both projects set UseRazorSourceGenerator=false and EmbedUntrackedSources=false. The test moved to package-symbols.cs and now also checks the decompressed PDB and every embedded source. Targeted check 1: a read-only Python scan of artifacts/packages/*.nupkg, run to confirm the nested layers are clean. It found no local path in any of the ten DLLs. Targeted check 2: an ilspycmd comparison of the packed Blazor and Plus DLLs with the default local build in the sample output, run because the fix changes how shipped components are compiled. The component code is the same. work.md records that the new test failed on the original Blazor DLL before the fix.

### M2 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: tools/dev-cli/endpoints/pack-command.cs:89

Opportunity. The Blazor and Plus packages still expose the worktree path outside their DLLs. Trigger (produced): build/TimeWarp.State.Blazor.PackageAssets.json and build/TimeWarp.State.Plus.PackageAssets.json in the current pack output hold absolute paths written by the .NET SDK. Impact: a developer's folder name stays public in two packages. Fix: in a separate card, rewrite those fields after the SDK generates the manifest, or raise it with the SDK, after checking how consumers use ContentRoot. Recurrence: have the package test scan every package entry for the repo root. Rationale for wontfix: the card's fix and Done when cover DLLs only, its constraint says to change only what it names, and beta.26 already shipped the path. No card for it was found on this branch's board.

## Reviewer summary

Round 2 passes with no open findings. No packed DLL contains the worktree path any more, so the card's "Done when" is met.

M1 (bug) is fixed. In CI builds, the Blazor and Plus projects now compile Razor from intermediate files and leave untracked source text out of the symbols. I scanned the seven packages from the recorded pack. All ten DLLs, including the three analyzers, have embedded symbols and Source Link. None has a local path in its raw bytes, its decompressed symbols or its embedded sources. The package test now reads those same layers, and work.md records that it failed on the original Blazor DLL.

Because the fix changes how the shipped Razor components are compiled, I decompiled both DLLs and compared them with the default local build. The differences are member order, version and commit metadata, generated name hashes and doc comments shown by the decompiler. The component code is the same.

M2 (suggestion) stays wontfix on this card. The Blazor and Plus packages still show a local folder name in build/<PackageId>.PackageAssets.json, which the .NET SDK writes. It is not a DLL, and beta.26 already shipped it. I found no card for it on this branch's board, so one still needs to be filed.

I did not run the build, tests, audit or hooks. The checks were a read-only Python scan and an ilspycmd comparison of files already on disk. The restated goal matches the task. I added the review outcome to `## Results` in work.md and left it unstaged.
