# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 4d9b82e7241b4917d80249778d5c33d7da71ea96..d5d25e3e8d68356493ec3ea5d6fb4e5219598a64
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: samples/00-state-action-handler/auto/overview.md:14

Violation. Relative links to source and project files were invalid on the published docs site in all five guides. Fixed in 7d8a01d9: those links are gone and the code is shown through DocFX includes. The only relative link left in the five guides goes from action tracking to the WebAssembly counter article, which is in the docset and resolves to overview.html in the generated page. Results now records a DocFX build with no warnings from these guides.

### M2 — Severity: bug — Status: fixed

- Location: samples/00-state-action-handler/wasm/overview.md:12

Violation. The guides told the reader to clone and run this repository, with no code and no package install steps. Fixed in 7d8a01d9: each guide creates a template project, installs pinned State and Mediator packages (plus Plus for tracking and routing), includes the compiled sample files and runs the app. The generated pages contain 9, 6, 6, 7 and 10 code blocks, which matches the 38 recorded includes. I generated the Auto, Server and WebAssembly templates in a temporary folder with `dotnet new ... --no-restore`, because a guide path that differs from the .NET 11 template would leave duplicate files on Linux. Every replaced file exists at the stated path and case. Results records all five guides followed from empty folders outside the repository.

### M3 — Severity: suggestion — Status: fixed

- Location: samples/00-state-action-handler/auto/overview.md:21

Opportunity. The Auto command cloned the moving master branch and overrode the State package version. Fixed in 7d8a01d9: the clone and the override are gone, and the guide builds a separate project with explicit package versions. Round 1 M2 accepted pinned versions. What remains is keeping those pins current, recorded as M5.

### M4 — Severity: suggestion — Status: fixed

- Location: samples/03-routing/wasm/ai.prompt.md:12

Opportunity. The agent prompt depended on steps that had been deleted from the guides. Fixed in 7d8a01d9: the file is deleted, and the routing guide builds Sample03Wasm on its own.

### M5 — Severity: nit — Status: wontfix

- Location: samples/00-state-action-handler/auto/overview.md:20

Opportunity. All five guides pin State 12.0.0-beta.26 and Mediator 15.0.0-beta.13 as literals, while the included code follows the current samples. I found nothing that updates those literals. Trigger (produced): a sample starts using an API newer than beta.26, or beta.27 is released. Impact: the guide would stop compiling in the first case, and would install an old version with an unneeded Plus persistence note in the second. Fix: bump the pins when beta.27 is on NuGet.org and drop the notes at samples/02-action-tracking/wasm/overview.md:59 and samples/03-routing/wasm/overview.md:55. Recurrence: a dev CLI release check that compares the guide versions with the released version (proposed). Wontfix rationale: these are the published versions the guides were tested with, beta.27 is not published yet, and this card stops before a release.

### M6 — Severity: nit — Status: wontfix

- Location: documentation/docfx.json:26

Opportunity. The exclude `samples/**/ai.prompt.md` matches nothing now that the only such file is deleted. Trigger (produced): the deletion in 7d8a01d9. Impact: one unused config line and no effect on the site. Fix: delete the line the next time docfx.json is edited. Recurrence: none needed. Wontfix rationale: it is harmless, and the card limits edits to the tutorials.

## Reviewer notes

I reviewed the fix delta 4f49c41e..d5d25e3e: the five rewritten overview.md files, the deleted routing prompt and the updated work.md record. I compared the guides with the sample sources they include, the source changes since v12.0.0-beta.26, and the implementer's generated DocFX pages.

Round 1 findings: M1 to M4 are fixed. The generated pages show all 38 includes as code blocks, and no include is left unrendered.

Following the guides: I generated the Auto, Server and WebAssembly templates in a temporary folder with no restore or build. Every file a guide replaces exists at the stated path and case, the namespaces match the project names, and each host has an `http` launch profile. The Auto step that makes the generator private matches the sample project file.

Plus workaround: in beta.26 the load handler's constructor requires IPersistenceService, and in current source it is optional. The note is correct and names the version it applies to. The tracking guide also gives the extra using line it needs, and the routing sample already has that using.

Plan alignment: the guides now match the card and the task 186 fix, with code from the compiled samples and corrected install steps. The misread noted in round 1 is resolved, and I updated that note in work.md.

Recorded gates: Results covers browser runs from empty folders outside the repository, a DocFX build, a repository build and an audit. I did not rerun any of them.

New findings: two nits, both wontfix. The pinned package versions need a bump at the next release (M5), and one DocFX exclude no longer matches a file (M6). The round listed no screenshots.
