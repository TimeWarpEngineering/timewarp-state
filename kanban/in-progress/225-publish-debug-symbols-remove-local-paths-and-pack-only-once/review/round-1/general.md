# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b1b7f4a6382f8f8fc80f1f6ea9e8e1e2c62b4359..196857ca1fa7252d8485b6df47638cbd60ffe8a7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/timewarp-state-packaging-tests/nupkg-content-tests.cs:192

Violation. Two packed DLLs still contain the worktree path, and the new test does not see it. Trigger (produced): the `dev pack` output now in artifacts/packages. source/Directory.Build.props:24 sets EmbedUntrackedSources=true, so the generated Razor sources are embedded in the PDB, and their `#pragma checksum` and `#line` directives hold absolute paths. ContinuousIntegrationBuild maps the document names but not the text of those sources. Example from lib/net11.0/TimeWarp.State.Blazor.dll: `#line (1,12)-(1,47) "/home/steve/worktrees/.../task-225-.../source/timewarp-state-blazor/features/components/components/TimeWarpJavaScriptInterop.razor"`. Two embedded sources are affected in TimeWarp.State.Blazor.dll and six in timewarp-state-plus.dll. The other eight DLLs are clean. Impact: the card's Done when (no worktree path in every packed library DLL) is not met, embedding the PDBs now ships these paths inside the DLLs, and the statement in work.md that all ten DLLs have no worktree path is wrong. AssertEmbeddedSymbols misses it because it scans the raw DLL bytes and the PDB document names, while each embedded source is a separately compressed blob inside the compressed PDB. Fix: keep the absolute paths out of the embedded sources. The simplest candidate is EmbedUntrackedSources=false, set explicitly because the SDK defaults an empty value to true; the cost is that generated files are no longer viewable from the symbols. Mapping the paths in the Razor generator output is the alternative if the SDK supports it. Then correct the Results text. Recurrence: extend AssertEmbeddedSymbols to read each document's EmbeddedSource custom debug information (GUID 0E8A571B-6926-466E-B4AD-8AB04611F5FE), inflate it when its leading int32 size is above zero, and assert the repo root is absent; also scan the decompressed PDB bytes. The test must fail on the current packages before the fix. Targeted check: a read-only Python script (`python3 -I -`) that inflated the embedded PDBs and their embedded sources in artifacts/packages/*.nupkg, run because the test cannot see inside the nested compression.

### M2 — Severity: suggestion — Status: wontfix

- Location: tools/dev-cli/endpoints/pack-command.cs:89

Opportunity. The Blazor and Plus packages also expose the worktree path outside their DLLs. Trigger (produced): in the current pack output, build/TimeWarp.State.Blazor.PackageAssets.json and build/TimeWarp.State.Plus.PackageAssets.json hold absolute ContentRoot values, and the Plus file also has an absolute OriginalItemSpec. The .NET 11 SDK's GeneratePackageAssetsManifestFile task writes them, and ContinuousIntegrationBuild does not change them. The published TimeWarp.State.Plus 12.0.0-beta.26 already contains such a path. Impact: a developer's folder name stays public in two packages, although the title of RR-delivery-09 speaks of the published packages. Fix: in a separate card, rewrite those fields after the SDK generates the manifest, or raise it with the SDK, after checking how consumers' ReadPackageAssetsManifest uses ContentRoot. Recurrence: have the package test scan every entry for the repo root, not only DLLs. Rationale for wontfix here: the card's fix and Done when are limited to DLLs, its constraint says to change only what it names, the leak predates this change, and the fix means altering an SDK-generated file. No open card found covers it; task 226 checks entry names only.

## Reviewer notes

Reviewed the full product diff against the original task and the implementer's restated goal, which match. RR-delivery-02: DebugType is embedded, IncludeSymbols and SymbolPackageFormat are deleted, and a search finds no leftover snupkg reference. RR-delivery-04: every GeneratePackageOnBuild setting and override is gone, along with the obsolete note in pack-command.cs. The recorded build in a fresh worktree created no feed directory. RR-delivery-09: dev pack passes ContinuousIntegrationBuild=true. A scan of the seven existing packages shows an embedded PDB in all ten DLLs, no local path in the raw DLL bytes or decompressed PDBs, and Source Link mapped to /_/. The remaining gap is the embedded generated Razor sources in the Blazor and Plus DLLs, which still hold the worktree path and which the new test does not read (M1). The same two packages also carry the path in an SDK-generated JSON manifest, which is outside this card's DLL scope (M2, wontfix). scripts/package.cs still packs without the CI property, but task 228 already deletes that script, so it is not a finding. The recorded validation covers the build, pack, package test and audit; its claim that all ten DLLs have no worktree path is wrong for two of them and is part of M1. Conclusion: a fix pass is needed for M1.
