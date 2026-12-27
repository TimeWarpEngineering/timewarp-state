# Replace the six render flags with one stored reason

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-blazor-11:** Replace six render flags with one stored reason and one narrow veto.
- [x] **RR-blazor-02:** Constructed: after a render trigger returns false, the component drops its next render.
- [x] **RR-blazor-03:** Constructed: a parameter-check override can lose the render after an async load, and misses private cascading values.
- [x] **RR-blazor-04:** `RenderReason` cannot report three of its eight values.

## What to do

- Store one pending reason. A subscription reason must survive the `ReRender()` call that follows it.
- The parameter veto ends when the synchronous call returns its task, also after an exception.
- Remove each `RenderReason` value that cannot be observed, or give it a meaning that a test can see.
- Read private cascading parameters too. That is a separate cause (RR-blazor-03).

Update the sample 06 page, which describes today's reasons. Test a rejected trigger followed by an ordinary event.

## Findings

### RR-blazor-11

- **Where:** `component.cs:88-156`; `component.register-render-trigger.cs:55-87`; `component.check-complex-parameter-changed.cs:35-36,64-76`;
  `component.render-mode.cs:40-53`
- **Final wording:** Six flags are cleared in two unequal places. The missed private cascading parameter has another cause. Fix: One stored reason, and a parameter veto that ends when the synchronous call returns its task, also on an exception. A pending subscription reason must survive the `ReRender()` that follows it.

### RR-blazor-02

- **Where:** `component.register-render-trigger.cs:81-86`; `component.cs:98-127,149`
- **Final wording:** A trigger check that returns false can suppress the next render when no other flag is set, including the render of the handler that caused it. Fix: Delete `ShouldReRenderWasCalled`. Test a rejected trigger followed by an ordinary event.

### RR-blazor-03

- **Where:** `component.check-complex-parameter-changed.cs:44-49,64,110-126`; `component.cs:98-127`; `component.render-mode.cs:40-53`
- **Final wording:** The veto outlives the synchronous call, and reflection reads public properties only. RR-blazor-11 fixes the first part. The private cascading parameter needs its own change.
- **Fix:** let the parameter check veto only the render that `base.SetParametersAsync` requests before it returns, then clear the flag. Include non-public properties in the lookup.

### RR-blazor-04

- **Where:** `component.render-reasons.cs:19-29`; `component.cs:98-127`; `component.register-render-trigger.cs:73,91,96`
- **Final wording:** `UntrackedParameter` is never set, `RenderTrigger` is overwritten in normal use, and `StateHasChanged` is reported only in rare flag combinations. The Design region describes two others wrongly. Fix: Remove a value or give it a meaning a test can see, as part of RR-blazor-11.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T20 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
Resume note from the coordinator (CodeAlta session), 2026-12-27.
The code is finished. Only the evidence gate stopped the walk. It names the page with route "/" `evidence/page.png`, and the folder holds `evidence/home.png`.
Rename the screenshot with git mv to `evidence/page.png`, and correct its line in `evidence/readme.md` and the link in `## Results`. Keep the readme line in the documented shape: `- evidence/page.png route / principal anonymous look at ...`. Take a new screenshot only if the page changed since. Remove the `## Blocked` section, commit, and go on.
```
