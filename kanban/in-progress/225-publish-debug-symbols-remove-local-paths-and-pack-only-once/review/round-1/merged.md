# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b1b7f4a6382f8f8fc80f1f6ea9e8e1e2c62b4359..196857ca1fa7252d8485b6df47638cbd60ffe8a7
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 1 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-state-packaging-tests/nupkg-content-tests.cs:192

Violation. Two packed DLLs still contain the worktree path, and the new test does not see it. Trigger (produced): the `dev pack` output now in artifacts/packages. source/Directory.Build.props:24 sets EmbedUntrackedSources=true, so the generated Razor sources are embedded in the PDB, and their `#pragma checksum` and `#line` directives hold absolute paths. ContinuousIntegrationBuild maps the document names but not the text of those sources. Example from lib/net11.0/TimeWarp.State.Blazor.dll: `#line (1,12)-(1,47) "/home/steve/worktrees/.../task-225-.../source/timewarp-state-blazor/features/components/components/TimeWarpJavaScriptInterop.razor"`. Two embedded sources are affected in TimeWarp.State.Blazor.dll and six in timewarp-state-plus.dll. The other eight DLLs are clean. Impact: the card's Done when (no worktree path in every packed library DLL) is not met, embedding the PDBs now ships these paths inside the DLLs, and the statement in work.md that all ten DLLs have no worktree path is wrong. AssertEmbeddedSymbols misses it because it scans the raw DLL bytes and the PDB document names, while each embedded source is a separately compressed blob inside the compressed PDB. Fix: keep the absolute paths out of the embedded sources. The simplest candidate is EmbedUntrackedSources=false, set explicitly because the SDK defaults an empty value to true; the cost is that generated files are no longer viewable from the symbols. Mapping the paths in the Razor generator output is the alternative if the SDK supports it. Then correct the Results text. Recurrence: extend AssertEmbeddedSymbols to read each document's EmbeddedSource custom debug information (GUID 0E8A571B-6926-466E-B4AD-8AB04611F5FE), inflate it when its leading int32 size is above zero, and assert the repo root is absent; also scan the decompressed PDB bytes. The test must fail on the current packages before the fix. Targeted check: a read-only Python script (`python3 -I -`) that inflated the embedded PDBs and their embedded sources in artifacts/packages/*.nupkg, run because the test cannot see inside the nested compression.

### M2 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: tools/dev-cli/endpoints/pack-command.cs:89

Opportunity. The Blazor and Plus packages also expose the worktree path outside their DLLs. Trigger (produced): in the current pack output, build/TimeWarp.State.Blazor.PackageAssets.json and build/TimeWarp.State.Plus.PackageAssets.json hold absolute ContentRoot values, and the Plus file also has an absolute OriginalItemSpec. The .NET 11 SDK's GeneratePackageAssetsManifestFile task writes them, and ContinuousIntegrationBuild does not change them. The published TimeWarp.State.Plus 12.0.0-beta.26 already contains such a path. Impact: a developer's folder name stays public in two packages, although the title of RR-delivery-09 speaks of the published packages. Fix: in a separate card, rewrite those fields after the SDK generates the manifest, or raise it with the SDK, after checking how consumers' ReadPackageAssetsManifest uses ContentRoot. Recurrence: have the package test scan every entry for the repo root, not only DLLs. Rationale for wontfix here: the card's fix and Done when are limited to DLLs, its constraint says to change only what it names, the leak predates this change, and the fix means altering an SDK-generated file. No open card found covers it; task 226 checks entry names only.

## Reviewer summary

Round 1 needs a fix pass: two of the ten packed DLLs still contain the worktree path, so the card's "Done when" is not met.

What works: all ten DLLs in the seven packages from the recorded pack carry an embedded PDB, and its Source Link data maps to `/_/`. The automatic packing, its `=false` overrides and the separate symbol settings are gone, and artifacts/packages holds no .snupkg files.

M1 (bug, open): TimeWarp.State.Blazor.dll and timewarp-state-plus.dll still hold the full /home/steve/worktrees/... path. It sits in the generated Razor sources embedded in their PDBs. The new test passes because it reads only the raw DLL bytes and the PDB document names, and those sources are compressed inside the PDB.

M2 (suggestion, wontfix on this card): the .NET SDK also writes the worktree path into build/<PackageId>.PackageAssets.json in the Blazor and Plus packages. The published Plus beta.26 already has it. The card's fix and "Done when" cover DLLs only, so I left it out. The packages will still show a local folder name after M1 is fixed, so I recommend a separate card.

I did not run the build, tests, audit or hooks. I ran read-only Python scans of the .nupkg files already in artifacts/packages to check one suspicion: that compressed data in the packages could hide a local path. The restated goal matches the task, so there is no misread to record. I added the round 1 review status to `## Results` in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1
