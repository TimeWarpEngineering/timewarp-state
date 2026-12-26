# RR-inspector-11 by grok-4.7 (reviewer-grok)

RR-inspector-11 Revise

The readme and one Design sentence disagree with the code. The finding also treats a true readme sentence and several accurate Design glosses as the same drift, and its remedy would edit or delete those.

Trigger, produced by this repo: a reader of `source/timewarp-state-devtools/readme.md` and of the Design regions named below.

These sentences are real drift. Edit them.

- `readme.md:20`, under the State panel heading, says "Dark is the default" after naming the dark, light, and system modes. `InspectorState.Theme` is initialized to `ThemeSystem` (`inspector-state.cs:45` and again in `Initialize` at line 93). `ThemeLabel` renders that value as "System" (`inspector-view-helper.cs:34-39`). `wwwroot/tokens.css:8-9` uses a dark `:root` palette, and system mode follows `prefers-color-scheme` (`tokens.css:100-101`, `theme.js:9-11`). The selected mode still starts as system.
- `readme.md:15` says "Allow headers are on that route only" about `POST /ingest/spans`. `DevToolsIngestCors.Add` registers one policy, and `program.cs:56-57` passes that same flag to both `SpanIngestEndpoint.Map` and `ManifestIngestEndpoint.Map`. `dev-tools-ingest-cors.cs:11-14` states that only those two routes receive allow headers, and only when the policy is registered. With no origin list, neither route has them. `readme.md:26` ("the same CORS rule as `/ingest/spans`") already matches that. Leave it.
- `inspector-state.set-theme.cs:9-11` says the page dispatches `SetTheme` with the current theme after the first render, so a reconnected circuit re-applies its choice. The dispatch is real (`Inspector.razor:30-31`). The choice is not. The comment on that call says a reconnected circuit starts from default state, and `Initialize` sets `Theme` to `ThemeSystem` (`inspector-state.cs:84-93`). `SetTheme("system")` clears `data-theme` (`theme.js:9-11`). A new circuit applies system. It does not restore dark or light. The component comment matches the code, so the fix is to edit the Design sentence.
- `inspector-log.cs:21`, "True when new spans wait in the pause buffer," matches no member. `IsPaused` is the pause flag (`inspector-log.cs:50-58`). `Pending` is a private list, flushed only inside `SetPaused` (`inspector-log.cs:217-225`). Delete that sentence.
- The same false exclusivity is in the ingest Design regions the finding cites only as unlabeled lists: "CORS is required on this route only" at `span-ingest-endpoint.cs:13` and `manifest-ingest-endpoint.cs:13`. Both routes share the policy. Edit those two clauses.

Impact: the header label starts at System, the State-panel CORS sentence denies the manifest route the headers the code and `readme.md:26` give it, and the theme Design sentence says a reconnect restores the user's theme when the new circuit applies system.

Counterexamples to the rest of the claim. `inspector-log.cs:22-32` describes `FoldCurrent`, `FoldThrough`, `Add`, `WithSequence`, `SetPaused`, and `Clear`, including `Clear`'s `raiseChanged` flag (`inspector-log.cs:234-246`). Those members exist and the sentences match them. They omit the names. The same holds for the member glosses in `store-badge.cs:20-32` (`PrefixLength`, `Label`, `Tooltip`, `RuntimeLabel`, `Matches`), `store-selection.cs:16-25` (`Default`, `Effective`, `IsListed`), and `inspector-state.cs:16-24` (`Revision`, which `note-data-changed.cs:24` increments, `SelectedSequence`, `SelectedStoreId`, `Paused`, `IsNodeExpanded`, `IsDiffNodeExpanded`). That is unlabeled text that still matches the code. It is not drift. "Name the member or delete the line" would delete accurate Design text. Naming the members is optional. Recurrence: none. No analyzer owns prose in a readme or a Design region.

Corrected claim: Opportunity. Edit the false sentences only: `readme.md:20` (default theme is system), `readme.md:15` (both ingest routes share allow headers when the policy is on), `inspector-state.set-theme.cs:10-11` (a new circuit applies system), `inspector-log.cs:21` (no such flag), and the "this route only" clauses in both ingest endpoints. Leave `readme.md:26` and the accurate unlabeled glosses.

ORACLE_RESULT: Done

Status: complete
