# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 418ce590913f2e1aabfe5853399b35b4d80f3699..3381fb56fa64833da1cd3eaf9465ee4e006e91e7
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/topics/render-control.md:10

Opportunity (documentation drift). The render control topic still describes the behavior this change replaced. Trigger (produced): a reader follows this page, which links to sample 06, and sees different categories in the sample. The table at lines 10-15 omits RenderTrigger, StateHasChanged and UntrackedParameter, all of which are now reported. Line 12 defines Event by the deleted flags. Line 17 ties the detail only to ParameterChanged, but an admitted unregistered name is now UntrackedParameter. Line 33 says a Count change accepted by a registered trigger reports Subscription; it now reports RenderTrigger. Line 43 says returning true counts the name as a change without naming the new category. Impact: the published topic contradicts the code and the updated sample. Fix: add the three rows, define Event as Blazor's own unmarked request, and correct lines 17, 33 and 43. Recurrence: render-reason-tests.cs already pins the categories; keep the table in line with those cases.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: samples/06-render-control/wasm/sample-06-wasm/components/GuardedChild.razor:56

Opportunity. The sample 06 guarded card does not explain what its button now shows. Trigger (produced): click Admit unknown parameter. HandleUnregisteredParameter returns true, Blazor throws during assignment, and SetParametersAsync restores the pending reason in its finally block. The click then renders as Event with a blank detail. The card copy says only 'The hook records the reason', so the reader looks for UntrackedParameter in the facts below and finds Event. Fix: say on the card that the check records UntrackedParameter, that the refusal stops that pass, and that the click paints as Event. Related stale text to correct in the same edit: the comment at GuardedChild.razor:12 says 'Returning true paints and sets the detail', but the click paints, not the return value; the Design region at guarded-component.cs:8 says 'SetParametersAsync leaves its flag clear', and that flag was deleted; at samples/06-render-control/readme.md:44, 'The card catches that' now follows the Event sentence and should follow the refusal. Recurrence: judgment only, no check proposed.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-state-tests/timewarp-state-component/parameter-change-tests.cs:54

Opportunity. No test covers a pass that renders as UntrackedParameter. The only assertion reads RenderReason after assignment threw, and the next pass is Event. The task asks each RenderReason value to have a meaning a test can see, and this one is seen only on a path that never renders. Trigger: a component that returns true from HandleUnregisteredParameter and has a [Parameter(CaptureUnmatchedValues = true)] property. From reading the code, Blazor accepts the extra name there, so ShouldRender should consume UntrackedParameter and keep its detail. I did not run this case. Impact: the UntrackedParameter branch at timewarp-state-component.cs:95 could regress unnoticed. Fix: add one case with a captured-attributes property that asserts the synchronous ShouldRender decision is true, the category is UntrackedParameter, and the detail names the parameter. Recurrence: that test.

## Evidence

- evidence/page.png

## Reviewer summary

Round 1 review of task 207 at 3381fb56, general axis. The product change is sound, and I found no bugs. The six flags are gone. One pending reason and one parameter veto replace them, and the veto ends in a `finally` when the synchronous parameter call returns or throws. A subscription or trigger reason survives the `ReRender()` that follows it. A rejected trigger leaves nothing behind, so the next event renders. Private cascading properties are now compared.

Three suggestions are open:
- **M1:** `documentation/topics/render-control.md` still describes the old categories and says a trigger-accepted render reports `Subscription`.
- **M2:** The sample 06 guarded card says the hook records the reason, but the card then shows `Event` with no detail. Two comments in the sample are also stale.
- **M3:** No test covers a pass that actually renders as `UntrackedParameter`.

The implementer's restatement matches the task, so I recorded no misread. I reviewed the diff and the recorded results. I ran no build, test or audit, and no targeted command was needed. The recorded results cover the build, 23 unit cases, the audit and a Playwright pass on sample 06. They record no full `./bin/dev test` or end-to-end run, so CI has to supply that. The branch is 23 commits behind master. Master's `IStore` changes touch the `TestStore` that the new test reuses, so CI on the merged result matters.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
