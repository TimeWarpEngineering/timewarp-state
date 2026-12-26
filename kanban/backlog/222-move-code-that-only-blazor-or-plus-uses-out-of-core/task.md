# Move code that only Blazor or Plus uses out of core

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 201
- 210
- 213
- 221

## Decisions

- Yes. The Policies package is retired, once its useful rules are analyzers and Copic no longer uses it.

## Checklist

- [ ] **RR-x-08:** Move code out of core that only Blazor or Plus uses.

## What to do

- `PersistentStateAttribute`, `PersistentStateMethod` and `IPersistenceService` go to Plus.
- `Subscriptions`, `ITimeWarpStateComponent` and their event ids go to Blazor. The five `Subscriptions_*` ids move too.
- Keep the namespaces, so `timewarp-architecture` needs no source change. Then delete the `InternalsVisibleTo` grant to Blazor.

Task 188 looks at using core without Blazor. This move makes core smaller for it.

## Findings

### RR-x-08

- **Where:** `core/features/persistence/`; `core/subscriptions.cs`; `core/components/i-timewarp-state-component.cs`; `core/event-ids.cs:36-40,55-69`;
  `core/timewarp-state.csproj:66`
- **Final wording:** No core pipeline code uses these types. The five `Subscriptions_*` event ids have to move with the class, which synthesis did not list. Decide Q2 first.
- **Fix:** move the persistence types to Plus, and the subscriptions and event ids to Blazor. Keep the namespaces, so `timewarp-architecture`, which injects `Subscriptions` in five files, needs no source change. Then delete the `InternalsVisibleTo` grant to Blazor.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T36 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
