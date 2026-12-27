# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 93b8e0368c12e8fad97730fe5327e7565c051acc..13602b34e6d78eb729cc60739cedbe50388b6b54
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 2 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:109

Violation. The sample 05 page told users that load accepts an entry stored under the simple type name. Fixed in f55d8bf4: the sentences are deleted, and the compact default and no-migration sentences remain. evidence/page.png shows the corrected copy.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/readme.md:32

Opportunity (documentation drift). The Plus readme and the Design regions of persistent-state-attribute.cs and persistent-state-post-processor.cs described the deleted fallback. Fixed in f55d8bf4: the readme says save and load use only FullName and the configured options, and both regions point to PersistentStateStorageKey.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-telemetry/initialized-state-snapshot-handler.cs:50

Violation. The load span kind was a string literal outside the wire contract. Fixed in f55d8bf4: InspectorCapture.LoadKind = "load" exists, the handler uses it, the Design region and the export readme list it, and Refresh_The_Snapshot_On_Explicit_Reload asserts both the action and kind tags.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-telemetry/readme.md:75

Opportunity (documentation drift). The telemetry docs did not mention the Loaded span. Fixed in f55d8bf4: the telemetry readme, documentation/topics/telemetry.md and documentation/topics/devtools.md describe the span and its load kind. The first two also explain the diff baseline, and devtools.md explains the two startup rows. The text matches the handler.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:20

Opportunity (stale comments). Page comments said a load does not re-render. Fixed in f55d8bf4 on all three pages: the waits stay, and the comments give only the remaining reason (first shown value, or no click on the Initialize() defaults).

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: samples/overview.md:45

Opportunity (documentation drift). The 05-Persistence entry in the samples index still says "FullName write key, simple-name fallback on load (no migration framework)". The fix pass searched for "simple name", which misses the hyphenated form. Trigger (produced): reading the samples index. Impact: it advertises the behavior this task deleted and contradicts samples/05-persistence/readme.md:53. Fix: change the line to say that save and load use only the FullName key, with no migration framework. Recurrence: none structural; my search for "simple[- ](type )?name" over samples, source and documentation found no other stale fallback text.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/topics/persistence.md:66

Opportunity (documentation drift). The Trimming and AOT section still says "Persistence copies these options, resolver included." This task removed the copy: PersistenceService now holds TimeWarpStateOptions.JsonSerializerOptions itself (source/timewarp-state-plus/features/persistence/services/persistence-service.cs:34), and the post processor serializes with the same instance. Trigger (produced): reading the persistence topic. Impact: the page states a copy that no longer exists, 18 lines below the sentence about the case-insensitive copy that this branch did delete. Fix: say "Persistence uses these options directly, resolver included." Recurrence: none structural.

## Evidence

- page.png
- persistence-test-page.png
- server-side-persistence-test-page.png

## Reviewer summary

Round 2 review of task 199 at 13602b34. All five round 1 findings (M1 to M5) are fixed, and the fix pass added no runtime defect. The only runtime change in the fix is that the telemetry handler now uses the new InspectorCapture.LoadKind constant instead of the string "load"; the value on the wire is the same.

Two small documentation findings are open, so this needs one more fix pass. M6: samples/overview.md:45 still says sample 05 falls back to the simple name on load. M7: documentation/topics/persistence.md:66 still says persistence copies the JSON options, but this task deleted that copy. Each is a one-line edit.

I opened all three screenshots. The sample 05 page no longer mentions the old key, and both test pages show the restored counts and their buttons.

I ran no build, tests or audit. The recorded results list a clean build, an audit with no failures, and a Playwright smoke run for the fix pass. They do not say whether the build was repeated after the fix pass. The three changed test files, including the two new tag assertions, were compiled but not run locally, so CI must pass before merge. The restatement matches the task, so I recorded no misread. I added a round 2 note to work.md.

## Reviewer detail

fix pass needed for open findings M6, M7
