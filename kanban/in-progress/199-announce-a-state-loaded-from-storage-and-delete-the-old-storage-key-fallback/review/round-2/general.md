# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 93b8e0368c12e8fad97730fe5327e7565c051acc..13602b34e6d78eb729cc60739cedbe50388b6b54
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:109

Violation. The sample 05 page told users that load accepts an entry stored under the simple type name. Fixed in f55d8bf4: the sentences are deleted, and the compact default and no-migration sentences remain. evidence/page.png shows the corrected copy.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-plus/readme.md:32

Opportunity (documentation drift). The Plus readme and the Design regions of persistent-state-attribute.cs and persistent-state-post-processor.cs described the deleted fallback. Fixed in f55d8bf4: the readme says save and load use only FullName and the configured options, and both regions point to PersistentStateStorageKey.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-state-telemetry/initialized-state-snapshot-handler.cs:50

Violation. The load span kind was a string literal outside the wire contract. Fixed in f55d8bf4: InspectorCapture.LoadKind = "load" exists, the handler uses it, the Design region and the export readme list it, and Refresh_The_Snapshot_On_Explicit_Reload asserts both the action and kind tags.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-telemetry/readme.md:75

Opportunity (documentation drift). The telemetry docs did not mention the Loaded span. Fixed in f55d8bf4: the telemetry readme, documentation/topics/telemetry.md and documentation/topics/devtools.md describe the span and its load kind. The first two also explain the diff baseline, and devtools.md explains the two startup rows. The text matches the handler.

### M5 — Severity: nit — Status: fixed

- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:20

Opportunity (stale comments). Page comments said a load does not re-render. Fixed in f55d8bf4 on all three pages: the waits stay, and the comments give only the remaining reason (first shown value, or no click on the Initialize() defaults).

### M6 — Severity: suggestion — Status: open

- Location: samples/overview.md:45

Opportunity (documentation drift). The 05-Persistence entry in the samples index still says "FullName write key, simple-name fallback on load (no migration framework)". The fix pass searched for "simple name", which misses the hyphenated form. Trigger (produced): reading the samples index. Impact: it advertises the behavior this task deleted and contradicts samples/05-persistence/readme.md:53. Fix: change the line to say that save and load use only the FullName key, with no migration framework. Recurrence: none structural; my search for "simple[- ](type )?name" over samples, source and documentation found no other stale fallback text.

### M7 — Severity: suggestion — Status: open

- Location: documentation/topics/persistence.md:66

Opportunity (documentation drift). The Trimming and AOT section still says "Persistence copies these options, resolver included." This task removed the copy: PersistenceService now holds TimeWarpStateOptions.JsonSerializerOptions itself (source/timewarp-state-plus/features/persistence/services/persistence-service.cs:34), and the post processor serializes with the same instance. Trigger (produced): reading the persistence topic. Impact: the page states a copy that no longer exists, 18 lines below the sentence about the case-insensitive copy that this branch did delete. Fix: say "Persistence uses these options directly, resolver included." Recurrence: none structural.

## Reviewer notes

Reviewed the fix delta 78ee335b..13602b34 against M1 to M5, and reread the library part of the full branch diff for context. All five earlier findings are resolved. The LoadKind constant has the same value as the old literal, is listed in the wire contract, and is asserted by the test on both tags. The new telemetry and DevTools text matches the handler: a Loaded activity, kind load, a state.snapshot event, and a refreshed diff baseline. The persistence and page comment edits match the code.

The restatement in work.md matches the task, so there is no misread to record.

A wider wording search found two leftover lines: the samples index still names the simple-name fallback (M6), and the persistence topic still says the JSON options are copied (M7). Both are documentation only.

Screenshots: the sample 05 page shows the restored draft under a fitting title, both storage keys as full type names, and no fallback text. The Persistence page (WebAssembly) shows counts 16 and 5, and the Server Side Persistence page (Server) shows 21 and 8. The increment buttons are present on both, and the counts match the recorded smoke run. Titles, placement and copy fit the content.

No build, test or audit command was run. The changed tests are recorded as compiled, not run, so CI is the first proof that they pass.
