# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 13602b34e6d78eb729cc60739cedbe50388b6b54..3ea7d422a8600bc09fb21c3d6f599aee029de150
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:109

Violation. The sample 05 page told users that load accepts an entry stored under the simple type name. Fixed in f55d8bf4: the sentences are deleted. The round 3 delta does not touch the page, and evidence/page.png shows the corrected copy.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/readme.md:32

Opportunity (documentation drift). The Plus readme and two Design regions described the deleted fallback. Fixed in f55d8bf4: the readme says save and load use only FullName, and the Design regions match the code.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-telemetry/initialized-state-snapshot-handler.cs:50

Violation. The load span kind was a string literal outside the wire contract. Fixed in f55d8bf4: the handler uses InspectorCapture.LoadKind, which the Design region of inspector-capture.cs lists.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-telemetry/readme.md:75

Opportunity (documentation drift). The telemetry docs did not mention the Loaded span. Fixed in f55d8bf4: the telemetry readme, documentation/topics/telemetry.md and documentation/topics/devtools.md describe it. The round 3 delta does not touch them.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:20

Opportunity (stale comments). Page comments said a load does not re-render. Fixed in f55d8bf4 on all three pages: the waits stay, and the comments give only the remaining reason.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: samples/overview.md:45

Opportunity (documentation drift). The samples index still advertised a simple-name fallback on load. Fixed in 0bbae320: the line now reads "Save and load use only Type.FullName (no migration framework)", which matches PersistentStateStorageKey.ForState, the key source for both the load service and the post processor.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/topics/persistence.md:66

Opportunity (documentation drift). The Trimming and AOT section said persistence copies the JSON options. Fixed in 0bbae320: it now says persistence uses these options directly, resolver included. PersistenceService holds the TimeWarpStateOptions.JsonSerializerOptions instance, and persistent-state-post-processor.cs:152 serializes with the same one.

## Evidence

- page.png
- persistence-test-page.png
- server-side-persistence-test-page.png

## Reviewer summary

Round 3 review of task 199 at 3ea7d422. No findings are open, and the disposition is clean.

Since round 2, only two documentation lines changed outside the kanban folder. Both round 2 findings are fixed. M6: samples/overview.md:45 now says save and load use only Type.FullName. M7: documentation/topics/persistence.md:66 now says persistence uses the configured JSON options directly. I checked both statements against the persistence service, the post processor and the storage key helper, and they are correct. The delta does not touch the code or pages behind M1 to M5, so those stay fixed. A search of samples, source, documentation and tests found no remaining text that describes the old key fallback.

I opened all three screenshots. Sample 05 shows the restored draft and full-name keys with no old-key text, and both test pages show the restored counts and their buttons.

I ran no build, tests or audit. The recorded results list a clean build and an audit with no failures and three warnings, both repeated after the round 2 fixes, plus an earlier Playwright smoke run. The three changed test files were compiled but not run locally, so CI must pass before merge. The branch was 5 commits behind master according to ganda context, which did not fetch. The restatement matches the task, so I recorded no misread. I added the round 3 result and disposition to work.md and left it unstaged.
