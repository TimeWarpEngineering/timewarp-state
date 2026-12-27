# Delete obsolete Blazor code

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 194
- 208

## Checklist

- [ ] **RR-blazor-13:** Delete compatibility code and code that nothing uses.

## What to do

Delete the old render-subscription types, the JSON request templates, the empty exception constructor and the unreachable branch. Move `RenderModeDisplay` to the test app. Keep `RegisterRenderTriggerCondition` and `ShouldReRender<TState>`, because Copic calls them. Check a
trimmed publish before deleting the warning lists.

## Findings

### RR-blazor-13

- **Final wording:** Most of the list is unused, but Copic calls `RegisterRenderTriggerCondition` and `ShouldReRender<TState>`. Fix: Delete the obsolete render-subscription types, the JSON request templates, the empty constructor and the branch that cannot run. Keep those two methods. Check a publish before removing the warning lists.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T23 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
