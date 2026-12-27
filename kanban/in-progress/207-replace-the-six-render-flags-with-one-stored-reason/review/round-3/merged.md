# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: e4b753e6e39b5ec43c50046d22b0630d2eae40a2..e5dd80148df6ba560d64bbe3ce2043f180837160
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/topics/render-control.md:10

Opportunity (documentation drift). The render control topic described the behavior this change replaced. Fixed in 1c7fbd20: the table lists UntrackedParameter, RenderTrigger and StateHasChanged, and the Event, detail, Count trigger and HandleUnregisteredParameter text matches the code. The round 3 delta changes only the table heading and the first-render sentence, and the rows remain correct.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: samples/06-render-control/wasm/sample-06-wasm/components/GuardedChild.razor:54

Opportunity. The sample 06 guarded card did not explain what its button shows. Fixed in 1c7fbd20: the card says the check records UntrackedParameter, Blazor refuses the assignment before that pass can render, and the click renders as Event with no detail. evidence/page.png shows that state. The sample is unchanged in this delta.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-state-tests/timewarp-state-component/parameter-change-tests.cs:61

Opportunity. No test covered a pass that renders as UntrackedParameter. Fixed in 1c7fbd20: Render_With_The_Untracked_Name_When_Blazor_Captures_It asserts the captured value, the synchronous decision, the category and the detail. The test is unchanged in this delta.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: documentation/topics/render-control.md:8

Opportunity (documentation drift). The topic implied that the first render always reports None. Fixed in d738ed5f: it now says RenderReason is None on that render unless parameter comparison has already recorded ParameterChanged or UntrackedParameter. This matches SetRenderReasonForParameterChange, which assigns RenderReason directly, and the two first-render assertions in render-reason-tests.cs. The table heading now reads 'When the component reports it', which also covers reasons set before ShouldRender runs.

## Evidence

- evidence/page.png

## Reviewer summary

Round 3 review of task 207 at e5dd8014, general axis, covering the change since e4b753e6. M4 is fixed, no new findings came up, and nothing is open, so the review is clean.

- **M4 fixed:** The render control topic now says that on the first render `RenderReason` is `None` unless parameter comparison has already recorded `ParameterChanged` or `UntrackedParameter`. That matches the code, the renderer test and the Text filter card in the screenshot.
- **Table heading:** It changed from "When `ShouldRender` assigns it" to "When the component reports it". This is also more accurate, because parameter comparison can set the reason before `ShouldRender` runs.
- **M1, M2 and M3 stay fixed:** Outside the kanban folder, this fix pass changed only two lines of that topic.

The implementer's restatement still matches the task, so I recorded no misread. I added the review disposition to `## Results` in `work.md` and left it unstaged for the host.

I ran no build, test, audit or targeted command. Fix pass 3 records a clean build, the renderer case passing and an audit with no failures. No full test or end-to-end run is recorded, so CI has to cover those. The branch is 26 commits behind master.
