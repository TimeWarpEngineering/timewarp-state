# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1a168d2b2215ba171b07064ea72a70e5ca4f4118..93b8e0368c12e8fad97730fe5327e7565c051acc
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:109

Violation. The sample 05 page still shows users "Load also accepts a leftover entry stored under the simple type name. The next save writes the full name." The task says to delete the text in sample 05 that explains the fallback; only the readme and the draft-note-state.cs comment were changed. Trigger (produced): open the sample home page. Impact: the page states behavior this change removed, and a user with an old entry silently gets defaults. Fix: delete those two sentences from the paragraph; keep the compact default and the no-migration sentences. Recurrence: none structural; search samples, source and documentation for "simple name", "simple type name" and "leftover" in this fix pass.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-plus/readme.md:32

Opportunity (documentation drift). Three more places still describe the deleted fallback. (1) source/timewarp-state-plus/readme.md:32-33, the package readme, says load tries FullName and then the simple Name, and that load is property-name case-insensitive so leftover PascalCase entries hydrate. (2) source/timewarp-state/features/persistence/attributes/persistent-state-attribute.cs:6-12, Design region, says entries fall back to Name on load. (3) source/timewarp-state-plus/features/persistence/pipeline/persistent-state-post-processor.cs:20-22, Design region, says load tries FullName first, then the simple Name. Trigger (produced): reading the package readme or either file. Impact: consumers expect old entries to load, and the Design regions now contradict persistent-state-storage-key.cs. Fix: say that save and load use only FullName and the configured JsonSerializerOptions, and drop the fallback and case-insensitive sentences. Recurrence: PersistentStateStorageKey already owns the rule, so the other regions can point to it instead of restating it.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state-telemetry/initialized-state-snapshot-handler.cs:50

Violation. The new span kind is the string literal "load", written to both timewarp.state.action and timewarp.state.kind. The Design region of source/timewarp-state-devtools-export/inspector-capture.cs says the span tag names and values are the wire contract with the DevTools viewer and that callers use the constants and do not copy the strings; the sibling value is InspectorCapture.InitKind. Trigger (produced): any successful load with snapshots on emits a kind value that the contract does not list. Impact: the viewer in timewarp-dev-tools has no constant to read for load rows and must copy the string, and a later rename would be an untracked wire break. Fix: add public const string LoadKind = "load" next to InitKind, use it in the handler, and add it to the constant list in the inspector-capture.cs Design region and in source/timewarp-state-devtools-export/readme.md:57. Recurrence: assert the timewarp.state.kind and timewarp.state.action tags in Refresh_The_Snapshot_On_Explicit_Reload, as the init test does.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-telemetry/readme.md:75

Opportunity (documentation drift). The telemetry docs describe only the Initialized snapshot. The new {StateTypeName}.Loaded activity, with kind load and a state.snapshot event, is missing from source/timewarp-state-telemetry/readme.md:75, documentation/topics/telemetry.md:34 and documentation/topics/devtools.md:40. Trigger (produced): a persistent state loads with snapshots on, and a reader sees a span no document explains. Impact: the automatic load now adds a second snapshot span for one state creation, which looks like a duplicate without an explanation. Fix: add one entry to the readme events list for the Loaded activity, its tags, and that it refreshes the snapshot cache so the next change is a diff against the loaded value; add a short mention in the two topic pages. Recurrence: the LoadKind constant from M3 gives the docs one name to cite.

### M5 — Severity: nit — Status: open

- Axis: general
- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:20

Opportunity (stale comments). Comments on the pages that wait for a load still say a load does not re-render, which this change made false: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:20 ("does not itself re-render") and :44-45 (credits the event handler for the re-render after Load()), tests/test-app/test-app-client/pages/PersistenceTestPage.razor:19, and tests/test-app/test-app-client/pages/ServerSidePersistenceTestPage.razor:19. Trigger (produced): reading those files. Impact: the stated reason for the waits is wrong, so a later reader may add refresh calls or remove a wait that is needed. Fix: keep the waits and state only the remaining reason: the first displayed value is the loaded one, and a click cannot act on the Initialize() defaults. Recurrence: none structural.

## Reviewer summary

Round 1 review of task 199 at 93b8e036. The runtime change is correct. A successful load publishes one StateLoadedNotification after the store accepts the replacement, Blazor re-renders subscribers through the existing filters, and telemetry records a Loaded snapshot. Reads use only the full type name, and the case-insensitive JSON copy is gone.

Five findings are open. Two are bugs: the sample 05 page still tells users that an entry under the simple type name loads (the task asked for that text to go), and the new "load" telemetry kind is a string literal although the wire contract requires a constant on InspectorCapture. Two suggestions cover a package readme and two Design regions that still describe the deleted fallback, and telemetry docs that do not mention the Loaded span. One nit covers page comments that say a load does not re-render.

I ran no build, tests or audit. The recorded results say the build passed with zero warnings and the audit passed 46 checks. The three changed test files were compiled but not run locally, so CI must pass before merge. I read the ignored generated mediator output for the test app and decompiled the mediator generator into a temp folder, to confirm the new handlers are linked and that one class may handle two notifications. The restatement matches the task, so I recorded no misread. I added a round 1 note to work.md.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
