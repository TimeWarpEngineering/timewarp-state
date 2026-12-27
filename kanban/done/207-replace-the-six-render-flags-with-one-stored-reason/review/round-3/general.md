# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: e4b753e6e39b5ec43c50046d22b0630d2eae40a2..e5dd80148df6ba560d64bbe3ce2043f180837160
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/topics/render-control.md:10

Opportunity (documentation drift). The render control topic described the behavior this change replaced. Fixed in 1c7fbd20: the table lists UntrackedParameter, RenderTrigger and StateHasChanged, and the Event, detail, Count trigger and HandleUnregisteredParameter text matches the code. The round 3 delta changes only the table heading and the first-render sentence, and the rows remain correct.

### M2 — Severity: suggestion — Status: fixed

- Location: samples/06-render-control/wasm/sample-06-wasm/components/GuardedChild.razor:54

Opportunity. The sample 06 guarded card did not explain what its button shows. Fixed in 1c7fbd20: the card says the check records UntrackedParameter, Blazor refuses the assignment before that pass can render, and the click renders as Event with no detail. evidence/page.png shows that state. The sample is unchanged in this delta.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-state-tests/timewarp-state-component/parameter-change-tests.cs:61

Opportunity. No test covered a pass that renders as UntrackedParameter. Fixed in 1c7fbd20: Render_With_The_Untracked_Name_When_Blazor_Captures_It asserts the captured value, the synchronous decision, the category and the detail. The test is unchanged in this delta.

### M4 — Severity: nit — Status: fixed

- Location: documentation/topics/render-control.md:8

Opportunity (documentation drift). The topic implied that the first render always reports None. Fixed in d738ed5f: it now says RenderReason is None on that render unless parameter comparison has already recorded ParameterChanged or UntrackedParameter. This matches SetRenderReasonForParameterChange, which assigns RenderReason directly, and the two first-render assertions in render-reason-tests.cs. The table heading now reads 'When the component reports it', which also covers reasons set before ShouldRender runs.

## Reviewer notes

I reviewed the delta from e4b753e6 to e5dd8014. Outside the kanban folder it changes two lines of documentation/topics/render-control.md. No source, sample or test file changed.

Prior findings: I checked the new first-render sentence against the component partials. Parameter comparison assigns RenderReason directly, before Blazor's first render skips ShouldRender, so ParameterChanged or UntrackedParameter can show on that render. A StateHasChanged or ReRender request during initialization sets only the pending reason, so the first render still reports None in that case. The sentence is correct for both. The renderer test asserts ParameterChanged with its detail for a changed private cascading value, and None for an unchanged one. M4 is fixed. M1, M2 and M3 are unaffected and stay fixed.

Plan: the restatement matches the task and its checklist. The one stored reason, the synchronous veto restored in a finally block, the non-public property lookup and the rejected trigger test are all present. No misread to record.

Recorded gates: fix pass 3 records a clean build, the renderer case and an audit with no failures, which covers a documentation change. No full test or end-to-end run is recorded, so CI covers those. I ran no gates and no targeted command.

Page: in evidence/page.png the title 'Which pass paints' fits the content and the sections follow a sensible order. The guarded card shows the refusal under its button, then Event and a dash for detail, as its copy says. The Text filter card shows ParameterChanged at one render, which agrees with the corrected topic. Every change shows Subscription and Count only shows RenderTrigger. The page needs no change.

Conclusion: four findings fixed, none open, disposition clean.
