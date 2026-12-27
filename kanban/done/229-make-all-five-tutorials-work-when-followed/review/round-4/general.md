# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 8011e9577cf20ece118e07a0d07fbb45b582097d..35763eddeb46631173190145645c511d7f9f390e
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: samples/00-state-action-handler/auto/overview.md:14

Violation. Relative links to source and project files were invalid on the published docs site in all five guides. Fixed in 7d8a01d9: the code is shown through DocFX includes instead. The round 4 delta adds no links, and the fix pass 4 record reports only three unrelated DocFX link warnings.

### M2 — Severity: bug — Status: fixed

- Location: samples/00-state-action-handler/wasm/overview.md:12

Violation. The guides told the reader to clone and run this repository, with no code and no package install steps. Fixed in 7d8a01d9: each guide creates a template project, installs published packages and includes the compiled sample files. The round 4 delta does not change that structure.

### M3 — Severity: suggestion — Status: fixed

- Location: samples/00-state-action-handler/auto/overview.md:21

Opportunity. The Auto command cloned the moving master branch and overrode the State package version. Fixed in 7d8a01d9: the guide builds a separate project with explicit package versions. The round 4 delta does not touch this file.

### M4 — Severity: suggestion — Status: fixed

- Location: samples/03-routing/wasm/ai.prompt.md:12

Opportunity. The agent prompt depended on steps that had been deleted from the guides. Fixed in 7d8a01d9 by deleting the file. It is still deleted at the reviewed commit.

### M5 — Severity: nit — Status: wontfix

- Location: samples/00-state-action-handler/auto/overview.md:20

Opportunity. All five guides pin State 12.0.0-beta.26 and Mediator 15.0.0-beta.13 as literals, while the included code follows the current samples. Trigger (produced): a sample starts using an API newer than beta.26, or beta.27 is released. Impact: the guide would stop compiling in the first case, and would install an old version with an unneeded Plus persistence note in the second. Fix: bump the pins when beta.27 is on NuGet.org and drop the notes at samples/02-action-tracking/wasm/overview.md:61 and samples/03-routing/wasm/overview.md:57. Recurrence: a dev CLI release check that compares the guide versions with the released version (proposed). Wontfix rationale: these are the published versions the guides were tested with, and this card stops before a release.

### M6 — Severity: nit — Status: wontfix

- Location: documentation/docfx.json:26

Opportunity. The exclude `samples/**/ai.prompt.md` matches nothing now that the only such file is deleted. Trigger (produced): the deletion in 7d8a01d9. Impact: one unused config line and no effect on the site. Fix: delete the line the next time docfx.json is edited. Recurrence: none needed. Wontfix rationale: it is harmless, and the card limits edits to the tutorials.

### M7 — Severity: suggestion — Status: fixed

- Location: samples/03-routing/wasm/overview.md:55

Opportunity (documentation drift). The routing guide said that scanning the Plus assembly registers `RouteState`, but the included Program.cs calls AddTimeWarpState() with no assemblies. Fixed in 7dbd06f4: the sentence now says `AddTimeWarpStateRouting()` registers `RouteState` and the reconciler that keeps the route stack in sync with the browser address. That matches source/timewarp-state-plus/extensions/service-collection-extensions.cs and the same file at tag v12.0.0-beta.26. The tracking guide correctly keeps its wording, because its sample names the Plus assembly.

## Reviewer notes

I reviewed the delta 8011e957..35763edd. It has one product change, a single sentence at samples/03-routing/wasm/overview.md:55. The rest is this task's kitchen files.

Correctness: I compared the new sentence with the sample's Program.cs, the routing extension method, and the reconciler's Purpose and Design regions. AddTimeWarpStateRouting() registers both RouteState and RouteStackLocationReconciler, and the reconciler truncates the route stack to the committed URL when the location changes. The v12.0.0-beta.26 tag registers the same two types, so the sentence is also true for the package the reader installs. M7 is fixed.

Tracking guide: its sentence about scanning the Plus assembly is unchanged and correct, because that sample sets the assemblies explicitly.

Plan alignment: against the merged master commit 2063c286, the only product differences are the five guides and the deleted routing prompt. I found no new misread of the task.

Recorded gates: fix pass 4 records a build, a DocFX build with the rendered paragraph checked, and an audit. That covers a prose-only change, and I did not rerun any of them.

Merge state: GitHub reports PR 754 as conflicting at the pushed head 7dbd06f4. A read-only merge check shows the conflict is only in this task's work.md. The local HEAD merged cleanly, but my round 4 edits to work.md conflict with master's copy again, so the host's landing step has to reconcile it. No CI checks are reported for 7dbd06f4 yet.

Earlier findings: M1 to M4 remain fixed, and M5 and M6 remain wontfix. There are no new findings, and the round listed no screenshots.
