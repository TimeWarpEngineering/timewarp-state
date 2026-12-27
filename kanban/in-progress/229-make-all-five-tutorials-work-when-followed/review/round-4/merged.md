# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 8011e9577cf20ece118e07a0d07fbb45b582097d..35763eddeb46631173190145645c511d7f9f390e
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 2 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: samples/00-state-action-handler/auto/overview.md:14

Violation. Relative links to source and project files were invalid on the published docs site in all five guides. Fixed in 7d8a01d9: the code is shown through DocFX includes instead. The round 4 delta adds no links, and the fix pass 4 record reports only three unrelated DocFX link warnings.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: samples/00-state-action-handler/wasm/overview.md:12

Violation. The guides told the reader to clone and run this repository, with no code and no package install steps. Fixed in 7d8a01d9: each guide creates a template project, installs published packages and includes the compiled sample files. The round 4 delta does not change that structure.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: samples/00-state-action-handler/auto/overview.md:21

Opportunity. The Auto command cloned the moving master branch and overrode the State package version. Fixed in 7d8a01d9: the guide builds a separate project with explicit package versions. The round 4 delta does not touch this file.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: samples/03-routing/wasm/ai.prompt.md:12

Opportunity. The agent prompt depended on steps that had been deleted from the guides. Fixed in 7d8a01d9 by deleting the file. It is still deleted at the reviewed commit.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: samples/00-state-action-handler/auto/overview.md:20

Opportunity. All five guides pin State 12.0.0-beta.26 and Mediator 15.0.0-beta.13 as literals, while the included code follows the current samples. Trigger (produced): a sample starts using an API newer than beta.26, or beta.27 is released. Impact: the guide would stop compiling in the first case, and would install an old version with an unneeded Plus persistence note in the second. Fix: bump the pins when beta.27 is on NuGet.org and drop the notes at samples/02-action-tracking/wasm/overview.md:61 and samples/03-routing/wasm/overview.md:57. Recurrence: a dev CLI release check that compares the guide versions with the released version (proposed). Wontfix rationale: these are the published versions the guides were tested with, and this card stops before a release.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: documentation/docfx.json:26

Opportunity. The exclude `samples/**/ai.prompt.md` matches nothing now that the only such file is deleted. Trigger (produced): the deletion in 7d8a01d9. Impact: one unused config line and no effect on the site. Fix: delete the line the next time docfx.json is edited. Recurrence: none needed. Wontfix rationale: it is harmless, and the card limits edits to the tutorials.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: samples/03-routing/wasm/overview.md:55

Opportunity (documentation drift). The routing guide said that scanning the Plus assembly registers `RouteState`, but the included Program.cs calls AddTimeWarpState() with no assemblies. Fixed in 7dbd06f4: the sentence now says `AddTimeWarpStateRouting()` registers `RouteState` and the reconciler that keeps the route stack in sync with the browser address. That matches source/timewarp-state-plus/extensions/service-collection-extensions.cs and the same file at tag v12.0.0-beta.26. The tracking guide correctly keeps its wording, because its sample names the Plus assembly.

## Reviewer summary

Round 4 review of task 229 at 35763edd: approved, with no open findings. The fix pass changed one sentence in the routing guide, and it resolves M7.

The guide now says `AddTimeWarpStateRouting()` registers `RouteState` and the reconciler that keeps the route stack in sync with the browser address. That matches the extension method in the current source and in the v12.0.0-beta.26 tag, which is the version the guide installs. It also matches the `Program.cs` shown just above the sentence. The tracking guide keeps its own wording, which is right because that sample does name the Plus assembly.

M1 to M4 stay fixed. M5 and M6 stay wontfix, so the disposition is accepted-exceptions.

I ran no build, test, audit or DocFX gates. The implementer's fix pass 4 record covers a build, a DocFX build with the rendered page checked, and an audit.

**Before merging PR 754** (https://github.com/TimeWarpEngineering/timewarp-state/pull/754):
- **Conflict:** GitHub reports the pushed head 7dbd06f4 as conflicting with master. The only conflicting file is this task's own `work.md`, because master already holds a later landed copy. The local HEAD merged cleanly in a read-only check. My round 4 edits to `work.md` conflict with master's copy again, so the host's landing step has to reconcile that file.
- **CI:** no checks have been reported for 7dbd06f4. The last CI run on the branch passed, but it was for the earlier head aa85e7b9. The `ci=Red` in the prior results came from the earlier tutorial conflict, which is resolved.

I updated the round 4 disposition in `work.md` and `review/disposition.md`, left both unstaged, and changed no product files.
