# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 3381fb56fa64833da1cd3eaf9465ee4e006e91e7..e4b753e6e39b5ec43c50046d22b0630d2eae40a2
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/topics/render-control.md:10

Opportunity (documentation drift). The render control topic described the behavior this change replaced. Fixed in 1c7fbd20: the table has rows for UntrackedParameter, RenderTrigger and StateHasChanged, Event is defined as a request without a pending reason, the detail paragraph covers both parameter categories, the Count example reports RenderTrigger, and the HandleUnregisteredParameter paragraph names UntrackedParameter. Each statement was checked against ShouldRender, ShouldReRender, ReRender and SetParametersAsync. A sentence added by the same edit is raised separately as M4.

### M2 — Severity: suggestion — Status: fixed

- Location: samples/06-render-control/wasm/sample-06-wasm/components/GuardedChild.razor:54

Opportunity. The sample 06 guarded card did not explain what its button shows. Fixed in 1c7fbd20: the card says the check records UntrackedParameter, Blazor refuses the assignment before that pass can render, and the click renders as Event with no detail. The code comment, the Design region in guarded-component.cs and step 6 of the sample readme are corrected. evidence/page.png shows the refusal, Event and a dash for detail, which agrees with the copy.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-state-tests/timewarp-state-component/parameter-change-tests.cs:61

Opportunity. No test covered a pass that renders as UntrackedParameter. Fixed in 1c7fbd20: Render_With_The_Untracked_Name_When_Blazor_Captures_It uses a CaptureUnmatchedValues property and asserts the captured value, a true synchronous ShouldRender decision, the UntrackedParameter category and the detail. By reading, dropping UntrackedParameter from the detail-preserving branch in ShouldRender would clear the detail and fail this test. The recorded results show it passing among 9 cases.

### M4 — Severity: nit — Status: open

- Location: documentation/topics/render-control.md:8

Opportunity (documentation drift, added by fix pass 2). The topic says 'Blazor skips this check on the first render. The initial `RenderReason` is `None`.' Read together, this says the first render reports None, which is wrong for a component that compares parameters. Trigger (produced): a component overrides a comparison method and receives a changed parameter on its first parameter set. SetRenderReasonForParameterChange assigns RenderReason directly at timewarp-state-component.check-complex-parameter-changed.cs:205, so the first render shows ParameterChanged with a detail. render-reason-tests.cs:36 asserts exactly that, and the Text filter card in evidence/page.png shows it at one render. Impact: the topic contradicts the test and the sample it links to. Fix: replace the second sentence with, for example, '`RenderReason` is then `None`, unless parameter comparison already recorded `ParameterChanged` or `UntrackedParameter`.' Recurrence: render-reason-tests.cs:36 and :43 already pin both first-render cases; no new check is needed.

## Reviewer notes

I reviewed the delta from 3381fb56 to e4b753e6: the render control topic, the sample 06 readme, GuardedChild.razor, guarded-component.cs, parameter-change-tests.cs, and the kitchen record and screenshot. No file under source/ changed in this delta.

Prior findings: I checked each new statement in the topic against the component partials. All seven table rows match the code, as do the detail text, the Count trigger example and the captured versus refused parameter explanation. The guarded card copy, comment, Design region and readme step now describe the refusal and the Event render correctly. The new test takes the path round 1 asked for. The component inherits the OnParametersSet probe, so ShouldRender runs inside the synchronous parameter pass and consumes UntrackedParameter. M1, M2 and M3 are fixed.

New defect: one added sentence in the topic says the initial RenderReason is None. The renderer test and the Text filter card both show ParameterChanged on a first render. That is M4, a one-sentence correction.

Plan: the restatement still matches the task and its checklist. No assertion was loosened or removed in this delta.

Recorded gates: fix pass 2 records a clean build, 9 parameter cases, the renderer case, the smoke steps and an audit with no failures. No full test or end-to-end run is recorded, so CI covers those. I ran no gates and no targeted command. Master added members to IStore and to TestStore; the members the renderer test calls are still present there.

Page: in evidence/page.png the title 'Which pass paints' fits the content and the sections follow a sensible order. The guarded card shows the refusal message under its button, then Event and a dash for detail, as its copy says. Every change shows Subscription and Count only shows RenderTrigger, matching the Subscriptions text. The page needs no change.

Conclusion: no bugs, three findings fixed, one nit open.
