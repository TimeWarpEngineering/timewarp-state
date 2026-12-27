# Keep the route stack in step with the current page

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 195

## Checklist

- [x] **RR-plus-03:** `RouteState` can run without its reconciler, and nothing reports it.
- [x] **RR-plus-04:** The top of the route stack is not always the current page.
- [x] **RR-plus-08:** Constructed: `PushRouteInfo` can store one page's URL with another page's title.
- [x] **RR-plus-17:** Delete code that nothing uses.

## What to do

- Leave one constructor for the container, the one that needs the reconciler. A host that forgets `AddTimeWarpStateRouting()` then gets a clear error.
- Record the route when the URL or the title changes. `GoBack` first compares the top entry with the current address.
- Read the address and the title in one script call, and discard a stale result before changing the stack.
- Then delete the page notifier.

**Affects `timewarp-architecture`:** it never calls `AddTimeWarpStateRouting()`, so it must add that call when it upgrades.

## Findings

### RR-plus-03

- **Where:** `plus/features/routing/route-state/route-state.cs:22-31`; `plus/extensions/service-collection-extensions.cs:23-29`
- **Final wording:** `timewarp-architecture` never calls `AddTimeWarpStateRouting()`, the container picks the constructor without the reconciler, and nothing reports it. The stale stack is not on screen there. Fix: Make the sender-only and the JSON constructor non-public, so the missing registration fails.

### RR-plus-04

- **Where:** `plus/features/routing/components/TwPageTitle.razor:5-7,21-29`; `plus/features/routing/route-state/route-state.go-back.cs:13,52-57`;
  `plus/features/routing/components/TwBreadcrumb.razor:64-74`
- **Final wording:** The route is stored only on the first render, so a parameter change or a late title is missed, and `GoBack` counts from the wrong entry. Fix: record when the URL or title changes, and compare the top entry with the current address.
- **Fix:** record the route when the URL or the title changes, and have `GoBack` compare the top entry with `NavigationManager.Uri` before it counts steps.

### RR-plus-08

- **Where:** `plus/features/routing/route-state/route-state.push-route-info.cs:41-47`
- **Final wording:** A second navigation while the title is read can store one page's URL with another page's title, and can drop newer entries. `timewarp-dev-tools-app` runs this path. Fix: Read the address and the title in one script call, and discard a stale result before changing the stack.

### RR-plus-17

- **Final wording:** Part of the list is in use: two hosts import `download-file.js`, the test app uses the theme, and the absence test guards a removal. Fix: Delete the unused interface, the unread attribute, the template tests and the duplicate setting. Move the notifier with RR-plus-04. Keep the boundary cases of the go-back tests. Timers are Q1.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T31 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
Resume note from the coordinator (CodeAlta session), 2026-12-27.
The code is finished. Only the evidence gate stopped the walk. In `evidence/readme.md` the `covers` clause of `evidence/routes.png` names `TimeWarpPageRenderNotifier`, which this change deletes. The gate accepts the clause only when EVERY name in it is a file or route that the change adds or modifies, so the whole clause counts for nothing.
Rewrite it as `covers Routes, TwPageTitle, document-title`. Do not copy the screenshot. Remove the `## Blocked` section, commit, and go on. If origin/master has moved, merge it into the branch first.
```

2026-12-27

```text
Resume note from the coordinator (CodeAlta session), 2026-12-27.
Only the evidence gate stopped the walk again. In `evidence/readme.md`, the `covers` clause of `evidence/tw-page-title.png` names `TimeWarp.State.Plus.lib.module`. The gate takes the part after the last dot for a file extension, so it does not match. Write the full file name with its extension: `covers TwPageTitle, document-title, TimeWarp.State.Plus.lib.module.js`. The same spelling (with `.ts`) passed in task 194.
Do not copy a screenshot. Remove the `## Blocked` section, commit, and go on with the review of the fixes for M1, M2 and M3.
```
