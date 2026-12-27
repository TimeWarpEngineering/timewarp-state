# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1a168d2b2215ba171b07064ea72a70e5ca4f4118..93b8e0368c12e8fad97730fe5327e7565c051acc
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:109

Violation. The sample 05 page still shows users "Load also accepts a leftover entry stored under the simple type name. The next save writes the full name." The task says to delete the text in sample 05 that explains the fallback; only the readme and the draft-note-state.cs comment were changed. Trigger (produced): open the sample home page. Impact: the page states behavior this change removed, and a user with an old entry silently gets defaults. Fix: delete those two sentences from the paragraph; keep the compact default and the no-migration sentences. Recurrence: none structural; search samples, source and documentation for "simple name", "simple type name" and "leftover" in this fix pass.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-state-plus/readme.md:32

Opportunity (documentation drift). Three more places still describe the deleted fallback. (1) source/timewarp-state-plus/readme.md:32-33, the package readme, says load tries FullName and then the simple Name, and that load is property-name case-insensitive so leftover PascalCase entries hydrate. (2) source/timewarp-state/features/persistence/attributes/persistent-state-attribute.cs:6-12, Design region, says entries fall back to Name on load. (3) source/timewarp-state-plus/features/persistence/pipeline/persistent-state-post-processor.cs:20-22, Design region, says load tries FullName first, then the simple Name. Trigger (produced): reading the package readme or either file. Impact: consumers expect old entries to load, and the Design regions now contradict persistent-state-storage-key.cs. Fix: say that save and load use only FullName and the configured JsonSerializerOptions, and drop the fallback and case-insensitive sentences. Recurrence: PersistentStateStorageKey already owns the rule, so the other regions can point to it instead of restating it.

### M3 — Severity: bug — Status: open

- Location: source/timewarp-state-telemetry/initialized-state-snapshot-handler.cs:50

Violation. The new span kind is the string literal "load", written to both timewarp.state.action and timewarp.state.kind. The Design region of source/timewarp-state-devtools-export/inspector-capture.cs says the span tag names and values are the wire contract with the DevTools viewer and that callers use the constants and do not copy the strings; the sibling value is InspectorCapture.InitKind. Trigger (produced): any successful load with snapshots on emits a kind value that the contract does not list. Impact: the viewer in timewarp-dev-tools has no constant to read for load rows and must copy the string, and a later rename would be an untracked wire break. Fix: add public const string LoadKind = "load" next to InitKind, use it in the handler, and add it to the constant list in the inspector-capture.cs Design region and in source/timewarp-state-devtools-export/readme.md:57. Recurrence: assert the timewarp.state.kind and timewarp.state.action tags in Refresh_The_Snapshot_On_Explicit_Reload, as the init test does.

### M4 — Severity: suggestion — Status: open

- Location: source/timewarp-state-telemetry/readme.md:75

Opportunity (documentation drift). The telemetry docs describe only the Initialized snapshot. The new {StateTypeName}.Loaded activity, with kind load and a state.snapshot event, is missing from source/timewarp-state-telemetry/readme.md:75, documentation/topics/telemetry.md:34 and documentation/topics/devtools.md:40. Trigger (produced): a persistent state loads with snapshots on, and a reader sees a span no document explains. Impact: the automatic load now adds a second snapshot span for one state creation, which looks like a duplicate without an explanation. Fix: add one entry to the readme events list for the Loaded activity, its tags, and that it refreshes the snapshot cache so the next change is a diff against the loaded value; add a short mention in the two topic pages. Recurrence: the LoadKind constant from M3 gives the docs one name to cite.

### M5 — Severity: nit — Status: open

- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:20

Opportunity (stale comments). Comments on the pages that wait for a load still say a load does not re-render, which this change made false: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:20 ("does not itself re-render") and :44-45 (credits the event handler for the re-render after Load()), tests/test-app/test-app-client/pages/PersistenceTestPage.razor:19, and tests/test-app/test-app-client/pages/ServerSidePersistenceTestPage.razor:19. Trigger (produced): reading those files. Impact: the stated reason for the waits is wrong, so a later reader may add refresh calls or remove a wait that is needed. Fix: keep the waits and state only the remaining reason: the first displayed value is the loaded one, and a click cannot act on the Initialize() defaults. Recurrence: none structural.

## Reviewer notes

Reviewed the whole diff against master, the task and its restatement, and the code the change reaches: Store commit and initialization, PersistenceLoads, the persistence post processor, Subscriptions and render triggers, the telemetry snapshot recorder tags, the DevTools export contract, the sample 05 and test-app pages, and the docs.

Correctness: the load handler publishes only after TryRollback accepts the replacement, and it records the load outcome before it publishes, so a save triggered by a subscriber sees a usable entry. Empty, unreadable, unavailable and rejected loads stay silent. Commit sets the previous state, so render triggers compare the old value with the loaded one. ReRender marshals through InvokeAsync, so publishing off the renderer thread is safe. The generated test-app mediator links StateLoadedRenderHandler. The decompiled generator iterates every implemented interface, so InitializedStateSnapshotHandler can handle both notifications. The storage key and JSON options now match between save and load.

Waits: the three pages that wait for initialization do so to gate the first displayed value and the controls. Keeping them matches the task.

Tests: the two fallback tests were replaced because the behavior was deliberately removed, and the task says so. New tests cover the ignored short key, publishing only an accepted replacement, the re-render, and the Loaded snapshot. They were compiled but not run locally, and execution is left to CI, as in task 198.

Conclusion: the runtime behavior is right, but the cleanup is incomplete. The visible sample text the task named is still there (M1), the new telemetry kind bypasses the wire-contract constants (M3), and docs, Design regions and comments still describe the old behavior (M2, M4, M5). There is no misread between the restatement and the task.
