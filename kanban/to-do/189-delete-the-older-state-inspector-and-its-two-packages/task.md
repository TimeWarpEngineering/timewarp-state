# Delete the older State inspector and its two packages

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-x-02:** The State inspector still exists in timewarp-state, with the same faults.

## What to do

The fixes in TimeWarpEngineering/timewarp-dev-tools#044 and TimeWarpEngineering/timewarp-dev-tools#045 are then needed only here. Before deleting, repeat the search for projects that reference the
  two packages.

## Findings

### RR-x-02

- **Where:** `P-state/inspector-log.cs`, `P-state/features/inspector/inspector-view.cs`, and
  `P-state/components/inspector/`; the older copies are in timewarp-state, `source/timewarp-state-devtools/`, at `3c65f84e`
- **Fix:** delete the older inspector and its two packages in timewarp-state instead of fixing it there. Then correct the
  passage in RR-delivery-12 that says they stay.

## Also part of this task

The repository review of this repository (task 186, recommendation T6) found two pieces of work that belong to the deletion:

- [ ] The AppHost of sample 04 starts this viewer. Give it another way to show spans, such as the Aspire dashboard. The retirement plan in task 176 does not allow a reference to `TimeWarp.DevTools.*` here.
- [ ] The exporter tests post to the test server of the viewer. Give them a small stand-in endpoint. A later task on sending to the viewer uses it too.

The deletion also settles the findings RR-channel-06, RR-channel-10, RR-inspector-01 to 05 and RR-inspector-07 to 11 of task 186. None of them needs a fix here. Read RR-channel-10 in `repo-review/disposition.md` there first.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T4 of the repository review in TimeWarpEngineering/timewarp-dev-tools#036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
