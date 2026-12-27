# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 13602b34e6d78eb729cc60739cedbe50388b6b54..3ea7d422a8600bc09fb21c3d6f599aee029de150
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:109

Violation. The sample 05 page told users that load accepts an entry stored under the simple type name. Fixed in f55d8bf4: the sentences are deleted. The round 3 delta does not touch the page, and evidence/page.png shows the corrected copy.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-plus/readme.md:32

Opportunity (documentation drift). The Plus readme and two Design regions described the deleted fallback. Fixed in f55d8bf4: the readme says save and load use only FullName, and the Design regions match the code.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-state-telemetry/initialized-state-snapshot-handler.cs:50

Violation. The load span kind was a string literal outside the wire contract. Fixed in f55d8bf4: the handler uses InspectorCapture.LoadKind, which the Design region of inspector-capture.cs lists.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-telemetry/readme.md:75

Opportunity (documentation drift). The telemetry docs did not mention the Loaded span. Fixed in f55d8bf4: the telemetry readme, documentation/topics/telemetry.md and documentation/topics/devtools.md describe it. The round 3 delta does not touch them.

### M5 — Severity: nit — Status: fixed

- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:20

Opportunity (stale comments). Page comments said a load does not re-render. Fixed in f55d8bf4 on all three pages: the waits stay, and the comments give only the remaining reason.

### M6 — Severity: suggestion — Status: fixed

- Location: samples/overview.md:45

Opportunity (documentation drift). The samples index still advertised a simple-name fallback on load. Fixed in 0bbae320: the line now reads "Save and load use only Type.FullName (no migration framework)", which matches PersistentStateStorageKey.ForState, the key source for both the load service and the post processor.

### M7 — Severity: suggestion — Status: fixed

- Location: documentation/topics/persistence.md:66

Opportunity (documentation drift). The Trimming and AOT section said persistence copies the JSON options. Fixed in 0bbae320: it now says persistence uses these options directly, resolver included. PersistenceService holds the TimeWarpStateOptions.JsonSerializerOptions instance, and persistent-state-post-processor.cs:152 serializes with the same one.

## Reviewer notes

Reviewed the delta since round 2 (13602b34..3ea7d422). Outside the kanban folder it is one line in documentation/topics/persistence.md and one line in samples/overview.md. Checked both against persistence-service.cs, persistent-state-post-processor.cs and persistent-state-storage-key.cs: save and load share the FullName key and the same JsonSerializerOptions instance, so both statements are correct. Searched samples, source, documentation and tests for simple name, short name, old key, fallback on load, case-insensitive and copied-options wording; no stale fallback or copy text remains. Reread the load request handler: it publishes one StateLoadedNotification only after the store accepts the replacement, as the task asks. The restatement matches the task. The recorded results cover this delta with a repeated build and audit. Viewed all three screenshots: titles match the content, restored values and buttons are present, and sample 05 has no old-key copy. No gates or targeted commands were run. No new findings; disposition clean.
