# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 418ce590913f2e1aabfe5853399b35b4d80f3699..3381fb56fa64833da1cd3eaf9465ee4e006e91e7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/topics/render-control.md:10

Opportunity (documentation drift). The render control topic still describes the behavior this change replaced. Trigger (produced): a reader follows this page, which links to sample 06, and sees different categories in the sample. The table at lines 10-15 omits RenderTrigger, StateHasChanged and UntrackedParameter, all of which are now reported. Line 12 defines Event by the deleted flags. Line 17 ties the detail only to ParameterChanged, but an admitted unregistered name is now UntrackedParameter. Line 33 says a Count change accepted by a registered trigger reports Subscription; it now reports RenderTrigger. Line 43 says returning true counts the name as a change without naming the new category. Impact: the published topic contradicts the code and the updated sample. Fix: add the three rows, define Event as Blazor's own unmarked request, and correct lines 17, 33 and 43. Recurrence: render-reason-tests.cs already pins the categories; keep the table in line with those cases.

### M2 — Severity: suggestion — Status: open

- Location: samples/06-render-control/wasm/sample-06-wasm/components/GuardedChild.razor:56

Opportunity. The sample 06 guarded card does not explain what its button now shows. Trigger (produced): click Admit unknown parameter. HandleUnregisteredParameter returns true, Blazor throws during assignment, and SetParametersAsync restores the pending reason in its finally block. The click then renders as Event with a blank detail. The card copy says only 'The hook records the reason', so the reader looks for UntrackedParameter in the facts below and finds Event. Fix: say on the card that the check records UntrackedParameter, that the refusal stops that pass, and that the click paints as Event. Related stale text to correct in the same edit: the comment at GuardedChild.razor:12 says 'Returning true paints and sets the detail', but the click paints, not the return value; the Design region at guarded-component.cs:8 says 'SetParametersAsync leaves its flag clear', and that flag was deleted; at samples/06-render-control/readme.md:44, 'The card catches that' now follows the Event sentence and should follow the refusal. Recurrence: judgment only, no check proposed.

### M3 — Severity: suggestion — Status: open

- Location: tests/timewarp-state-tests/timewarp-state-component/parameter-change-tests.cs:54

Opportunity. No test covers a pass that renders as UntrackedParameter. The only assertion reads RenderReason after assignment threw, and the next pass is Event. The task asks each RenderReason value to have a meaning a test can see, and this one is seen only on a path that never renders. Trigger: a component that returns true from HandleUnregisteredParameter and has a [Parameter(CaptureUnmatchedValues = true)] property. From reading the code, Blazor accepts the extra name there, so ShouldRender should consume UntrackedParameter and keep its detail. I did not run this case. Impact: the UntrackedParameter branch at timewarp-state-component.cs:95 could regress unnoticed. Fix: add one case with a captured-attributes property that asserts the synchronous ShouldRender decision is true, the category is UntrackedParameter, and the detail names the parameter. Recurrence: that test.

## Reviewer notes

I read the full diff, the five component partials it touches or depends on, Subscriptions, the sample 06 page and its cards, the changed tests, the render control topic, and the test-app pages that show render reasons.

Correctness: I traced these paths and found no lost render.
- First render, which bypasses ShouldRender: the pending reason is restored in the finally block, so it does not leak into a later pass.
- Unchanged parameters: only the unmarked synchronous request is vetoed. An explicit ReRender or StateHasChanged inside the pass still renders.
- Async parameter load: the completion request comes after the veto ends and renders as Event.
- Assignment that throws: the veto and the pending reason are both restored.
- Coalesced requests: RequestRender restores the earlier reason when Blazor does not call ShouldRender.
- Subscriptions: ShouldReRender is followed at once by ReRender, which carries Subscription or RenderTrigger onto the dispatcher. A rejected trigger sets nothing.
- Property lookup: it walks base types with DeclaredOnly, so private cascading properties on intermediate bases are found, and names match case-insensitively as Blazor's do.

One limit that is not a finding: the pending field is written off the dispatcher when an action completes on another thread. By reading, a very narrow interleaving could mislabel a pass or allow an extra render. I found no path that loses one, and I did not measure it.

Plan: the restatement matches the task and all four checklist items are implemented. The rejected-trigger test exists in render-reason-tests.cs and runs through HtmlRenderer. The changed assertions in parameter-change-tests.cs follow the intended contract change, because the veto now exists only inside the synchronous pass. They do not weaken the checks.

Recorded gates: build, 23 unit cases, audit and a Playwright pass on the sample are recorded. A full test run and end-to-end run are not, so CI covers those.

Page: in page.png the title 'Which pass paints' fits the content, the sections are in a sensible order, and the new Subscriptions and Practices copy matches the values shown (ParameterChanged for Label, Subscription on Every change, RenderTrigger on Count only). The guarded card copy falls short for its button, which is M2. The capture does not show the state after that button is clicked.

Conclusion: no bugs, three open suggestions covering stale documentation, sample copy and one missing test.
