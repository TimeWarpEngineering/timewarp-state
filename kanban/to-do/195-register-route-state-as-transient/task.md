# Register `RouteState` as transient

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-x-06:** Constructed: after a reset, the store can get the old `RouteState` object back.

## What to do

Use `TryAddTransient` in `plus/extensions/service-collection-extensions.cs:25`. `RouteStackLocationReconciler` stays scoped. Test with a reset before the first routing action, then check the token that the generated `PushRouteInfo` passes. `ChangeRoute` ignores
its token, so it cannot show the fault.

## Findings

### RR-x-06

- **Where:** `plus/extensions/service-collection-extensions.cs:25`; `core/store/store.cs:148`;
  `source/timewarp-state-source-generator/emitters/dispatch-method-emitter.cs:74-83`
- **Final wording:** When only the scoped registration applies, removing a `RouteState` that no action has replaced returns the same object with a cancelled token. It does not happen after every reset. Fix: Register it as transient. Test with the generated `PushRouteInfo`, because `ChangeRoute` ignores the token.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T7 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
