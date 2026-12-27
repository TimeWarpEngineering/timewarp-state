# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 4d9b82e7241b4917d80249778d5c33d7da71ea96..d5d25e3e8d68356493ec3ea5d6fb4e5219598a64
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 2 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: samples/00-state-action-handler/auto/overview.md:14

Violation. Relative links to source and project files were invalid on the published docs site in all five guides. Fixed in 7d8a01d9: those links are gone and the code is shown through DocFX includes. The only relative link left in the five guides goes from action tracking to the WebAssembly counter article, which is in the docset and resolves to overview.html in the generated page. Results now records a DocFX build with no warnings from these guides.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: samples/00-state-action-handler/wasm/overview.md:12

Violation. The guides told the reader to clone and run this repository, with no code and no package install steps. Fixed in 7d8a01d9: each guide creates a template project, installs pinned State and Mediator packages (plus Plus for tracking and routing), includes the compiled sample files and runs the app. The generated pages contain 9, 6, 6, 7 and 10 code blocks, which matches the 38 recorded includes. I generated the Auto, Server and WebAssembly templates in a temporary folder with `dotnet new ... --no-restore`, because a guide path that differs from the .NET 11 template would leave duplicate files on Linux. Every replaced file exists at the stated path and case. Results records all five guides followed from empty folders outside the repository.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: samples/00-state-action-handler/auto/overview.md:21

Opportunity. The Auto command cloned the moving master branch and overrode the State package version. Fixed in 7d8a01d9: the clone and the override are gone, and the guide builds a separate project with explicit package versions. Round 1 M2 accepted pinned versions. What remains is keeping those pins current, recorded as M5.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: samples/03-routing/wasm/ai.prompt.md:12

Opportunity. The agent prompt depended on steps that had been deleted from the guides. Fixed in 7d8a01d9: the file is deleted, and the routing guide builds Sample03Wasm on its own.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: samples/00-state-action-handler/auto/overview.md:20

Opportunity. All five guides pin State 12.0.0-beta.26 and Mediator 15.0.0-beta.13 as literals, while the included code follows the current samples. I found nothing that updates those literals. Trigger (produced): a sample starts using an API newer than beta.26, or beta.27 is released. Impact: the guide would stop compiling in the first case, and would install an old version with an unneeded Plus persistence note in the second. Fix: bump the pins when beta.27 is on NuGet.org and drop the notes at samples/02-action-tracking/wasm/overview.md:59 and samples/03-routing/wasm/overview.md:55. Recurrence: a dev CLI release check that compares the guide versions with the released version (proposed). Wontfix rationale: these are the published versions the guides were tested with, beta.27 is not published yet, and this card stops before a release.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: documentation/docfx.json:26

Opportunity. The exclude `samples/**/ai.prompt.md` matches nothing now that the only such file is deleted. Trigger (produced): the deletion in 7d8a01d9. Impact: one unused config line and no effect on the site. Fix: delete the line the next time docfx.json is edited. Recurrence: none needed. Wontfix rationale: it is harmless, and the card limits edits to the tutorials.

## Reviewer summary

Round 2 review of task 229 at d5d25e3e: approved. The four round 1 findings are fixed. I recorded two new nits as wontfix, so nothing is open.

The fix pass (7d8a01d9) rewrote all five guides. Each one now creates a project from a .NET 11 template, installs published packages, and shows the compiled sample files through DocFX includes. The conflicting routing prompt is deleted.

What I checked:
- The implementer's DocFX output shows code blocks for all 38 includes, with none left unrendered.
- I generated the Auto, Server and WebAssembly templates in a temporary folder, without restore or build. I wanted to rule out guide paths that don't match the .NET 11 templates. The paths, the project names and the `http` launch profile all match.
- The persistence workaround in the two Plus guides is right for beta.26. In that version the load handler requires `IPersistenceService`; in current source it is optional.

I did not build or run the tutorial apps. That evidence is the implementer's record: all five followed from empty folders outside the repository against NuGet.org packages, with browser checks. I ran no build, test, audit or DocFX gates.

Follow-ups:
- M5: when beta.27 is on NuGet.org, bump the pinned versions in the five guides and drop the two Plus notes.
- M6: `documentation/docfx.json` still excludes `ai.prompt.md` files, and none are left.

I updated the disposition and the misread note in `work.md` and wrote `review/disposition.md` (accepted-exceptions). I changed no product files.
