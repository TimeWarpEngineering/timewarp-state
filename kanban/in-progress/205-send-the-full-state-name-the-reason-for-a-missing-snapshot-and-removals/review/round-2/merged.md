# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 79c4683207e4246730eb04fb9a429236243d3a7a..32c3042ca3405c3160f7441e2e398967c82c3983
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-telemetry/state-snapshot-recorder.cs:81

Violation, now fixed. A store reset reported only the action's own state as removed, so the viewer kept old values for every other removed state. Fix in 6f80f855: StateSnapshotCache keeps the Type beside each JSON entry, and RemoveMissing evicts every cached type that FindState no longer returns. TryRecord adds one state.removed event per missing state, tagged with timewarp.state.state_full_name, including for the enclosing state. Actions with no enclosing state are scanned too. The schema stays at version 2. Recurrence: Report_Each_Removal_On_Reset_And_Restart_Both_Snapshots covers a two-state reset against the real Store.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/topics/devtools.md:86

Opportunity, documentation drift, now fixed. The docs described the deleted InspectorState filter and the old rules for init and load spans. Fix in 6f80f855: the filter paragraph is deleted from devtools.md. devtools.md, telemetry.md and the Telemetry readme now say a sampled listener receives init and load spans with snapshots off. telemetry.md names the full-name and reason tags, and the readme row lists the failed-action case. Both package readmes describe the name tag on removal events.

## Reviewer summary

I reviewed the fix pass (79c46832..32c3042c) against the task and round 1. M1 and M2 are both fixed, I found nothing new, and the disposition is clean.

M1: after a successful action, telemetry now checks every state type it has cached, not only the action's own state. Each state that is gone gets its own state.removed event carrying its full name, and its cached JSON is cleared. A new test uses the real store: it captures two states, resets the store inside an action, and expects two named removals and then a fresh snapshot of each state.

M2: the paragraph about dropping InspectorState spans is gone. The docs now say init and load spans appear even with snapshots off, name the two new tags, and cover the failed-action case.

The restatement still matches the task, so I recorded no misread. I ran no build, tests or audit. The recorded results cover the change: clean build, 26 telemetry, 56 DevTools and 69 Plus tests passed, and the audit had zero failures and four warnings.

Follow-up: a viewer that accepts schema 2 (timewarp-dev-tools task 071) must ship before any host upgrades to this State release. That viewer also has to stop using the filter constants deleted here.

I added the round 2 disposition to work.md and left it unstaged.
