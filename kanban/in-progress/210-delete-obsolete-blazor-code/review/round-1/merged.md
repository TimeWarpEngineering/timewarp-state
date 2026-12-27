# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 11ccb31b3f1a7dd2638f77292b3909bd009f87a6..544d6dd3ebe83b69b2ad9157737d4de0d9aaa121
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 1 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-state-blazor/extensions/service-collection-extensions.add-timewarp-state-blazor.cs:2

Opportunity. The Purpose line now reads "registers JavaScript dispatch, and the render-kind record." The comma is left over from the three-item list this change shortened. Trigger (produced): the edit in this change. Impact: the stated purpose of a public registration method reads as if an item is missing. Fix: "AddTimeWarpStateBlazor registers JavaScript dispatch and the render-kind record." Recurrence: none worth adding; this is prose.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/test-app/test-app-client/features/base/components/base-component.cs:18

Opportunity. The new [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(RenderModeDisplay))] on the BaseComponent constructor has no effect, and the file's Design region does not explain it. Trigger (produced): every trimmed publish of the test client. Two facts make it redundant. First, the constructor already calls OpenComponent<RenderModeDisplay>, whose type parameter carries DynamicallyAccessedMembers(All) in Microsoft.AspNetCore.Components 11.0.1 (checked by decompiling RenderTreeBuilder with ilspycmd). Second, the Blazor WebAssembly SDK defaults TrimMode to partial, and Test.App.Client does not set IsTrimmable, so the trimmer keeps the whole assembly. The old root was needed only because the component shipped in a trimmable package. Impact: a change that deletes unused code adds some, and it suggests a trimming risk that does not exist. Fix: delete the two attribute lines, and correct the work.md Notes line and the Results phrase that say the trim root moved. Recurrence: none needed once it is deleted.

### M3 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: tests/test-app/test-app-client/features/base/components/RenderModeDisplay.razor:1

Opportunity. Moving RenderModeDisplay removes the last type in the TimeWarp.Features.Developer namespace, and two org repositories still import that namespace. Trigger (produced): line 35 of source/container-apps/web/projects/web-spa/_Imports.razor in both timewarp-architecture and timewarp-dev-tools-app says @using TimeWarp.Features.Developer. Both are pinned to 12.0.0-beta.26, and neither uses a type from the namespace. Impact: their builds fail when they take the next package version; nothing breaks before then. Fix: delete that line in each repository with the version bump. Wontfix here because the break is intended, the card asks for the move, and the fix belongs in those repositories. The follow-up is recorded in work.md under Results. Recurrence: the compiler reports the missing namespace at the bump.

## Evidence

- render-mode-display.png

## Reviewer summary

Round 1 review of commit 544d6dd3 for task 210. I found no behaviour bugs, and every deletion the card names is done. The render-subscription context, the JSON request templates, the empty serialization constructor and the unreachable non-action branch are gone. RenderModeDisplay now lives in the test app. RegisterRenderTriggerCondition and ShouldReRender<TState> are untouched. The implementer's restatement matches the task, so I recorded no misread.

Two small findings are open for a fix pass. M1 is a comment left with broken grammar in the AddTimeWarpStateBlazor Purpose region. M2 is a DynamicDependency attribute added to the test app's BaseComponent that has no effect.

M3 is closed as wontfix because its fix belongs in two other repositories. timewarp-architecture and timewarp-dev-tools-app both import TimeWarp.Features.Developer, and no package declares that namespace any more. Each must delete that one line when it moves past 12.0.0-beta.26, or its build fails. I recorded this in work.md under Results.

I ran no build, test or audit. The implementer records a clean build, trimmed publishes before and after removing the warning lists, a Playwright check in Server and WebAssembly, and a passing audit. The changed test files were compiled but not run locally, so CI is the first run of those suites. For M2 I decompiled RenderTreeBuilder with ilspycmd to confirm its trimming annotation.

## Reviewer detail

fix pass needed for open findings M1, M2
