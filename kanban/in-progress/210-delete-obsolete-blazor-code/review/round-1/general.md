# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 11ccb31b3f1a7dd2638f77292b3909bd009f87a6..544d6dd3ebe83b69b2ad9157737d4de0d9aaa121
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: nit — Status: open

- Location: source/timewarp-state-blazor/extensions/service-collection-extensions.add-timewarp-state-blazor.cs:2

Opportunity. The Purpose line now reads "registers JavaScript dispatch, and the render-kind record." The comma is left over from the three-item list this change shortened. Trigger (produced): the edit in this change. Impact: the stated purpose of a public registration method reads as if an item is missing. Fix: "AddTimeWarpStateBlazor registers JavaScript dispatch and the render-kind record." Recurrence: none worth adding; this is prose.

### M2 — Severity: suggestion — Status: open

- Location: tests/test-app/test-app-client/features/base/components/base-component.cs:18

Opportunity. The new [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(RenderModeDisplay))] on the BaseComponent constructor has no effect, and the file's Design region does not explain it. Trigger (produced): every trimmed publish of the test client. Two facts make it redundant. First, the constructor already calls OpenComponent<RenderModeDisplay>, whose type parameter carries DynamicallyAccessedMembers(All) in Microsoft.AspNetCore.Components 11.0.1 (checked by decompiling RenderTreeBuilder with ilspycmd). Second, the Blazor WebAssembly SDK defaults TrimMode to partial, and Test.App.Client does not set IsTrimmable, so the trimmer keeps the whole assembly. The old root was needed only because the component shipped in a trimmable package. Impact: a change that deletes unused code adds some, and it suggests a trimming risk that does not exist. Fix: delete the two attribute lines, and correct the work.md Notes line and the Results phrase that say the trim root moved. Recurrence: none needed once it is deleted.

### M3 — Severity: suggestion — Status: wontfix

- Location: tests/test-app/test-app-client/features/base/components/RenderModeDisplay.razor:1

Opportunity. Moving RenderModeDisplay removes the last type in the TimeWarp.Features.Developer namespace, and two org repositories still import that namespace. Trigger (produced): line 35 of source/container-apps/web/projects/web-spa/_Imports.razor in both timewarp-architecture and timewarp-dev-tools-app says @using TimeWarp.Features.Developer. Both are pinned to 12.0.0-beta.26, and neither uses a type from the namespace. Impact: their builds fail when they take the next package version; nothing breaks before then. Fix: delete that line in each repository with the version bump. Wontfix here because the break is intended, the card asks for the move, and the fix belongs in those repositories. The follow-up is recorded in work.md under Results. Recurrence: the compiler reports the missing namespace at the bump.

## Reviewer notes

I reviewed the full product diff against the task card, the implementer's restatement and the original RR-blazor-13 finding with its two challenge rounds.

Render pipeline: without the instance flags the old context always answered "render", so removing it leaves [SuppressRender] as the only skip. The rewritten post-processor still awaits the handler first, lets a handler failure propagate without rendering, and logs render errors without failing the action.

JavaScript dispatch: the deleted non-action branch could not run. The generic Allow has an IAction constraint, the Type overload throws for a non-action, and Add is internal. Existing tests still cover the refusal and the unknown-name rejection.

Registration: the removed Design note about the post-processor failing to construct is no longer true, so deleting it is right. IStateRenderKind is optional where it is read.

Warning lists: the root Directory.Build.props sets TreatWarningsAsErrors for every project, no project overrides it, and IsAotCompatible stays on. The IL warnings therefore remain errors, and the card's trimmed publish check is recorded before and after.

Tests: the deleted tests covered only the deleted API. The one pipeline case worth keeping moved to render-subscriptions-tests.cs, and the suppression, internal-action and failure cases remain. No check was weakened, and the suppression baseline only shrank.

Documentation: overview.md and ai-context.md match the code. The remaining mentions are in version-specific migration and release notes, which describe those versions.

Screenshot: Counter Page has a title that matches its content and its selected menu entry. The render-mode block sits under the title and reports Server, InteractiveServerRenderMode and True, and both counters show 18. The moved component renders correctly.

Conclusion: the change is correct. Two small cleanups are open (M1, M2), and one downstream follow-up is recorded (M3).
