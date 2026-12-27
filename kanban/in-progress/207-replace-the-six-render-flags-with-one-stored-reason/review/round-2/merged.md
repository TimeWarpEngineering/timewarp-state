# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 3381fb56fa64833da1cd3eaf9465ee4e006e91e7..e4b753e6e39b5ec43c50046d22b0630d2eae40a2
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/topics/render-control.md:10

Opportunity (documentation drift). The render control topic described the behavior this change replaced. Fixed in 1c7fbd20: the table has rows for UntrackedParameter, RenderTrigger and StateHasChanged, Event is defined as a request without a pending reason, the detail paragraph covers both parameter categories, the Count example reports RenderTrigger, and the HandleUnregisteredParameter paragraph names UntrackedParameter. Each statement was checked against ShouldRender, ShouldReRender, ReRender and SetParametersAsync. A sentence added by the same edit is raised separately as M4.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: samples/06-render-control/wasm/sample-06-wasm/components/GuardedChild.razor:54

Opportunity. The sample 06 guarded card did not explain what its button shows. Fixed in 1c7fbd20: the card says the check records UntrackedParameter, Blazor refuses the assignment before that pass can render, and the click renders as Event with no detail. The code comment, the Design region in guarded-component.cs and step 6 of the sample readme are corrected. evidence/page.png shows the refusal, Event and a dash for detail, which agrees with the copy.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-state-tests/timewarp-state-component/parameter-change-tests.cs:61

Opportunity. No test covered a pass that renders as UntrackedParameter. Fixed in 1c7fbd20: Render_With_The_Untracked_Name_When_Blazor_Captures_It uses a CaptureUnmatchedValues property and asserts the captured value, a true synchronous ShouldRender decision, the UntrackedParameter category and the detail. By reading, dropping UntrackedParameter from the detail-preserving branch in ShouldRender would clear the detail and fail this test. The recorded results show it passing among 9 cases.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: documentation/topics/render-control.md:8

Opportunity (documentation drift, added by fix pass 2). The topic says 'Blazor skips this check on the first render. The initial `RenderReason` is `None`.' Read together, this says the first render reports None, which is wrong for a component that compares parameters. Trigger (produced): a component overrides a comparison method and receives a changed parameter on its first parameter set. SetRenderReasonForParameterChange assigns RenderReason directly at timewarp-state-component.check-complex-parameter-changed.cs:205, so the first render shows ParameterChanged with a detail. render-reason-tests.cs:36 asserts exactly that, and the Text filter card in evidence/page.png shows it at one render. Impact: the topic contradicts the test and the sample it links to. Fix: replace the second sentence with, for example, '`RenderReason` is then `None`, unless parameter comparison already recorded `ParameterChanged` or `UntrackedParameter`.' Recurrence: render-reason-tests.cs:36 and :43 already pin both first-render cases; no new check is needed.

## Evidence

- evidence/page.png

## Reviewer summary

Round 2 review of task 207 at e4b753e6, general axis, covering the change since 3381fb56. M1, M2 and M3 are fixed. One new nit, M4, is open, so I am asking for a short fix pass.

- **M1 fixed:** The render control topic now lists `UntrackedParameter`, `RenderTrigger` and `StateHasChanged`. Its descriptions of `Event`, the detail text, the Count trigger and the unregistered parameter hook match the code.
- **M2 fixed:** The guarded card explains why the click shows `Event` with no detail. The refreshed screenshot shows that state. The stale comment, Design region and readme step are corrected.
- **M3 fixed:** A new test covers a parameter pass that Blazor accepts and that reports `UntrackedParameter`, including the decision and the detail text.
- **M4 open (nit):** The fix added a sentence to the topic saying "The initial `RenderReason` is `None`", right after it says Blazor skips `ShouldRender` on the first render. A component that compares parameters can report `ParameterChanged` on its first render. The renderer test asserts this, and the Text filter card in the screenshot shows it. Rewording that one sentence fixes it.

No product source changed in this fix pass; it touched documentation, sample 06 and one test file. The implementer's restatement still matches the task, so I recorded no misread. I ran no build, test, audit or targeted command. The recorded results cover a clean build, 9 parameter cases, the renderer case, the smoke steps and the audit. They record no full test or end-to-end run, so CI has to cover those. The branch is 25 commits behind master. I compared master's `IStore` change with the `TestStore` the new renderer test uses, and saw no conflict in the members that test calls.

## Reviewer detail

fix pass needed for open findings M4
