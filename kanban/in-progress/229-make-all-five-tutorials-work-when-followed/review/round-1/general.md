# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3fa9dd1e289bf2cdf8c10b3a41ccfa8965fa701d..4d9b82e7241b4917d80249778d5c33d7da71ea96
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: samples/00-state-action-handler/auto/overview.md:14

Violation. Every new relative link to a source or project file is invalid on the published docs site, in all five guides. Trigger (produced): documentation/docfx.json publishes samples/**/*.md but does not include .cs, .razor, .csproj, global.json or Directory.Packages.props as content or resources. Checked with one targeted command, run because the recorded link check only tested the filesystem: `dotnet docfx build documentation/docfx.json` in a temporary git-archive copy of HEAD. It reported 46 InvalidFileLink warnings, 43 of them from these five files (auto 9, server 8, wasm 8, action tracking 8, routing 10). The generated page keeps hrefs such as sample-00-wasm/program.cs, and those files are not in the site output. Impact: the walkthrough sections depend on these links, so site readers cannot open any of the code. The previous pages used absolute GitHub URLs, and task 020 had cleared these warnings. Fix: use absolute GitHub blob URLs for files outside the docset, or DocFX code includes where the code belongs on the page (see M2). Keep relative links only for .md articles in the docset. Record a DocFX build in How to validate with no warnings from these five files. Recurrence: a dev CLI or CI step that fails on DocFX InvalidFileLink warnings (proposed; no workflow runs DocFX today).

### M2 — Severity: bug — Status: open

- Location: samples/00-state-action-handler/wasm/overview.md:12

Violation. The guides no longer teach the reader to build an app, and the card's install-step work was removed instead of corrected. Trigger (produced): a reader follows any of the five guides from an empty folder. They clone this repository and run its sample, and end with no project of their own. The five files now contain no C# or Razor code, no DocFX code include and no `dotnet add package` line. The card says to take the code from the compiled samples and correct the install steps and versions. The review behind it (kanban/done/186-repository-review-of-timewarp-state/repo-review/boundaries/consumers, RR-consumers-01) gives the fix: delete the pasted code, include it from the sample files with `[!code-csharp[Name](path)]`, and correct the install steps by hand. Impact: nothing in these guides says which packages a new app needs (TimeWarp.State, TimeWarp.State.Blazor, TimeWarp.Mediator, TimeWarp.Mediator.Generators, plus TimeWarp.State.Plus for 02 and 03) or that prerelease versions are required. readme.md:36 still recommends this sample as a step-by-step guide to building a Blazor app. The action-tracking setup (ActiveActionBehavior, IsAnyActive) has no other page under documentation/. Fix: restore short build steps in each guide: create the project, install the correct packages with prerelease or pinned versions, then add each file through a DocFX include of the compiled sample file. The clone-and-run block can stay as a quick start. Validate by following the steps in an empty folder outside the repository against the published packages. Recurrence: included code is compiled by the sample builds, and a DocFX build reports a missing include file.

### M3 — Severity: suggestion — Status: open

- Location: samples/00-state-action-handler/auto/overview.md:21

Opportunity. The Auto command clones the moving master branch but pins the State packages to 12.0.0-beta.26. Trigger (produced): the next release, or any sample change that uses an API newer than beta.26. Master is already at beta.27 and includes a breaking Blazor API removal, and the Auto host's program.cs already differs from the v12.0.0-beta.26 tag. Impact: the sentence at line 16 about a development version becomes wrong after the release, and the command stops compiling once the sample and the pinned package diverge. I found nothing that updates this literal. Fix: if M2 restores project-creation steps with prerelease packages, remove the pin. Otherwise clone the release tag with `--branch v12.0.0-beta.26` and drop the version override; at that tag the repository version is 12.0.0-beta.26, so source and packages match. Recurrence: a tag keeps source and packages at the same version, so they cannot drift apart.

### M4 — Severity: suggestion — Status: open

- Location: samples/03-routing/wasm/ai.prompt.md:12

Opportunity. The agent prompt beside the routing guide depends on steps this change deleted. Trigger (produced): an agent follows ai.prompt.md. It is told to create Sample03Wasm, implement everything from the Sample00 WebAssembly guide in that project, then add the routing features from overview.md. Neither guide contains implementation steps now. The task 186 finding names this file as a trigger for the original problem. Impact: the agent gets contradictory instructions and has to guess the implementation. Fix: delete ai.prompt.md, since DocFX already excludes it and it only repeats the order of the guides. If M2 restores the build steps and the file is kept, make its project name, order and paths match them. Recurrence: deleting the file leaves one set of instructions to maintain.

## Reviewer notes

I reviewed the five rewritten overview.md files against the sample projects they describe, the task card, the implementer's restatement and Results, and the task 186 review that produced the card.

Accuracy: the project paths, http launch profiles and ports, routes, starting count of 3, step of 5, button labels, service registrations, mediator scope files, tracking behavior and breadcrumb settings all match the sources. The relative links resolve on disk. TimeWarp.State and TimeWarp.State.Blazor 12.0.0-beta.26 are on NuGet.org and beta.27 is not, as the record says.

Published output: the guides are DocFX content. One DocFX build in a temporary copy showed that all 43 links to non-article files are invalid on the site (M1).

Plan alignment: the restatement copies the card's lines, so its wording does not conflict with the card. The implementation read 'take the code from the compiled samples' as 'run the samples', which dropped the code and the package install steps (M2). I recorded this misread under Learnings in work.md.

Maintenance: the Auto version pin will drift from master (M3), and the routing agent prompt now points at deleted steps (M4).

Recorded gates: Results covers a browser run of all five guides, a build and an audit. It has no DocFX build, which is part of M1. I did not rerun any gate. The round listed no screenshots.
