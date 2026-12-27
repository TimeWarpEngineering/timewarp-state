# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 2063c286023f3cfbd57d5063a0b07636dd2cf597..8011e9577cf20ece118e07a0d07fbb45b582097d
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 1 | 2 | 0 |
| nit | 0 | 0 | 2 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: samples/00-state-action-handler/auto/overview.md:14

Violation. Relative links to source and project files were invalid on the published docs site in all five guides. Fixed in 7d8a01d9: the code is shown through DocFX includes instead. The master merge did not bring the links back, and the fix pass 3 record reports a DocFX build with no warnings from these guides.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: samples/00-state-action-handler/wasm/overview.md:12

Violation. The guides told the reader to clone and run this repository, with no code and no package install steps. Fixed in 7d8a01d9: each guide creates a template project, installs published packages and includes the compiled sample files. The master merge kept that structure in both conflicting guides. Results records both guides followed again from empty folders after the merge.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: samples/00-state-action-handler/auto/overview.md:21

Opportunity. The Auto command cloned the moving master branch and overrode the State package version. Fixed in 7d8a01d9: the guide builds a separate project with explicit package versions. The round 3 delta does not touch this file.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: samples/03-routing/wasm/ai.prompt.md:12

Opportunity. The agent prompt depended on steps that had been deleted from the guides. Fixed in 7d8a01d9 by deleting the file. It is still deleted after the master merge.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: samples/00-state-action-handler/auto/overview.md:20

Opportunity. All five guides pin State 12.0.0-beta.26 and Mediator 15.0.0-beta.13 as literals, while the included code follows the current samples. Trigger (produced): a sample starts using an API newer than beta.26, or beta.27 is released. Impact: the guide would stop compiling in the first case, and would install an old version with an unneeded Plus persistence note in the second. The merge did add a new call to the tracking sample, AddTimeWarpStateRouting(), but that method and its namespace already exist in beta.26. Fix: bump the pins when beta.27 is on NuGet.org and drop the notes at samples/02-action-tracking/wasm/overview.md:61 and samples/03-routing/wasm/overview.md:57. Recurrence: a dev CLI release check that compares the guide versions with the released version (proposed). Wontfix rationale: these are the published versions the guides were tested with, and this card stops before a release.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: documentation/docfx.json:26

Opportunity. The exclude `samples/**/ai.prompt.md` matches nothing now that the only such file is deleted. Trigger (produced): the deletion in 7d8a01d9. Impact: one unused config line and no effect on the site. Fix: delete the line the next time docfx.json is edited. Recurrence: none needed. Wontfix rationale: it is harmless, and the card limits edits to the tutorials.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: samples/03-routing/wasm/overview.md:55

Opportunity (documentation drift). The routing guide says "Scanning the Plus assembly registers `RouteState`, which needs the reconciler supplied by the routing extension." The Program.cs included just above it calls AddTimeWarpState() with no options (samples/03-routing/wasm/sample-03-wasm/program.cs:30). With no assemblies configured, AddTimeWarpState uses only the calling assembly (source/timewarp-state/extensions/service-collection-extensions.add-timewarp-state.cs:44-47), so the Plus assembly is never included. AddTimeWarpStateRouting() registers both RouteState and the reconciler (source/timewarp-state-plus/extensions/service-collection-extensions.cs:25-26). beta.26 behaves the same way. The sentence came from master's old guide, whose code did name the Plus assembly. Trigger (produced): any reader who follows the routing guide and compares the explanation with the code. Impact: the tutorial gives a wrong reason for the one call it teaches, and points readers at an assembly scan that is not there. The app still runs. Fix: replace the second sentence with something like "`AddTimeWarpStateRouting()` registers `RouteState` and the reconciler that keeps its stack in step with the browser address." Leave samples/02-action-tracking/wasm/overview.md:59 as it is, because that sample does name the Plus assembly. Recurrence: none practical, since this is explanatory prose.

## Reviewer summary

Round 3 review of task 229 at 8011e957: one open finding, M7, a one-sentence fix in the routing guide. The rest of the master merge is sound.

I reviewed the change since round 2: merge commit aa85e7b9, which resolved conflicts in the tracking and routing guides, plus the updated work.md record. The merge kept this task's rewritten guides. Master's new routing registration now reaches the tracking guide through the included sample files. No product files outside the task's own six differ from the merged master commit.

M7: the routing guide now says that scanning the Plus assembly registers RouteState. The Program.cs shown just above that sentence does no such scan. In that sample, AddTimeWarpStateRouting() registers RouteState itself. The sentence came from master's old guide, where the code did name the Plus assembly. It is correct in the tracking guide.

What I checked:
- Both extension methods the guides call exist in the beta.26 source, and so does the namespace they import.
- The branch merges with the current local origin/master ref without conflicts.
- GitHub reports CI passing on PR 754 (https://github.com/TimeWarpEngineering/timewarp-state/pull/754). That PR's head is aa85e7b9; the only later commit changes work.md.

I ran no build, test, audit or DocFX gates and did not run the apps. The implementer's fix pass 3 record covers a build, a DocFX build, an audit and browser runs of both affected guides from empty folders.

M1 to M4 stay fixed, and M5 and M6 stay wontfix. I added the round 3 disposition to work.md and changed no product files. review/disposition.md still describes round 2.

## Reviewer detail

fix pass needed for open findings M7
