# Recommendations

- Written by: claude-opus-5-6 / fd774a28-adcf-4f9f-84c5-42af7e5bbb94, 2026-12-27
- Snapshot: `3f8af2846`. Nothing outside `kanban/` has changed in the source checkout since then (at `6c745317`).
- Built from the 67 Accept and 45 Revise rows in `disposition.md`. No build, test or audit was run for this step.
- **This is a proposal.** This review filed no task. T numbers are only labels.

## Summary

There are 46 tasks, and together they cover all 112 open findings. 44 are for this repository, T19 is for `timewarp-dev-tools`, and T34 is for Copic.

- **Start with T1 to T5.** They are small, need nothing else, and fix faults that users or releases meet today.
- **Then do the store and persistence tasks, T7 to T11.** They stop saved data from being overwritten, finished actions from being undone, and removed states from coming back.
- **T6 is already filed as task 189**, but its card misses two pieces of work. See T6.
- **Four questions are open** (next section). They affect 7 tasks. The other 39 can start without an answer.

## Questions for the owner

| Question | Tasks that depend on it | Proposed answer | If the answer is different |
|----------|-------------------------|-----------------|----------------------------|
| Q1. Should the timers feature be deleted from Plus? It is documented, but no org app uses it, and backlog task 110 lists it as unused | T32, T33 | Yes | T32 fixes two timer faults instead, and T33 also corrects the timers readme |
| Q2. Should the Policies package be retired, once its useful rules are analyzers and Copic no longer uses it? | T34, T35, T36 | Yes | Drop T34. T35 fixes the two wrong policies instead. T36 leaves the persistence types in core |
| Q3. Should CI collect code coverage from the unit suites, or should coverage collection be deleted? | T38 | Collect it | T38 deletes the collector, the upload step and the report, and records an audit exception |
| Q4. Is a documentation site build with `docfx` coming back? | T42 | No, so delete the tool | T42 moves `docfx` to a tool manifest in `documentation/` |

## How sure the findings are

- **Not double-checked:** 0 (IDs: none).
- **Correction not confirmed:** 0 (IDs: none).
- Every finding was challenged by a model other than the one that raised it.
- For 43 of the 45 Revise rows, the last challenger changed the wording once more and nobody checked that text. The exceptions are RR-plus-03 and RR-channel-06. Read the code again before starting a task that cites a Revise row.
- Most findings were read in the code, not reproduced. A task should first write the failing test that its finding describes.
- **Coverage is partial.** `documentation/topics/`, `ai-context.md`, the end-to-end assertions and the small tool folders were not read (`coverage.md`). No task here covers them.

## Tasks

Every task comes after the ones it depends on. A finding appears in more than one row when its fix has separate parts.

### Start here

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T1 | Let an app use Plus without persistence | - | RR-plus-01 |
| T2 | Give each end-to-end run its own server and port | - | RR-delivery-01 |
| T3 | Keep the `?` on parameters of generated action methods | - | RR-generator-01 |
| T4 | Make both sample 00 hosts respond to clicks outside Development | - | RR-consumers-02 |
| T5 | Stop shipping `tsconfig.json` and TypeScript sources in the Blazor package | - | RR-blazor-01, RR-blazor-14 |
| T6 | Delete the packaged State viewer and its two packages (filed as task 189) | - | RR-channel-10, RR-channel-06, RR-inspector-01, RR-inspector-02, RR-inspector-03, RR-inspector-04, RR-inspector-05, RR-inspector-07, RR-inspector-08, RR-inspector-09, RR-inspector-10, RR-inspector-11 |

### Store and persistence

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T7 | Register `RouteState` as transient | - | RR-x-06 |
| T8 | Keep one store entry per state that owns its token, lock and disposal | T7 | RR-core-09, RR-core-01, RR-core-03, RR-x-07 |
| T9 | Make loading and saving report their outcome, and never undo a finished action | T1 | RR-x-04, RR-x-02, RR-core-05, RR-x-07, RR-consumers-04 |
| T10 | Stop rollback, telemetry and saving from re-creating a removed state | T8, T9 | RR-x-01 |
| T11 | Announce a state loaded from storage, and delete the old storage key fallback | T9 | RR-x-03, RR-plus-15 |
| T12 | Handle a store reset while a tracked action runs | T8 | RR-plus-05 |
| T13 | Correct wrong names in core and delete its unused code | - | RR-core-06, RR-core-07, RR-core-08, RR-core-10, RR-core-11, RR-core-12 |

### Telemetry and export

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T14 | Report a state change only when the data changed | - | RR-channel-01, RR-channel-13, RR-x-07 |
| T15 | Make sending to the viewer reliable, and log when it fails | T6 | RR-channel-04, RR-channel-05, RR-channel-07, RR-channel-12 |
| T16 | Define the endpoint names and URL rules once, and delete unused export code | T15 | RR-channel-09, RR-channel-11, RR-channel-15 |
| T17 | Send the full state name, the reason for a missing snapshot, and removals | T10, T14 | RR-channel-08, RR-inspector-06, RR-x-01 |
| T18 | Decide how telemetry records a cancelled action, and correct its documentation | T6 | RR-channel-14, RR-channel-16 |
| T19 | In `timewarp-dev-tools`: read the new telemetry data, and add a health check to the viewer | T17 and a State release with it | RR-channel-04, RR-channel-08, RR-inspector-06, RR-x-01 |

### Blazor

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T20 | Replace the six render flags with one stored reason | - | RR-blazor-11, RR-blazor-02, RR-blazor-03, RR-blazor-04 |
| T21 | Fix disposal, ids and the token in the base components, and make `GetState` cheaper | T20 | RR-blazor-06, RR-blazor-07, RR-blazor-08, RR-blazor-15 |
| T22 | Correct the JavaScript interop messages and stop printing payloads | T5 | RR-blazor-09, RR-blazor-10, RR-blazor-12 |
| T23 | Delete obsolete Blazor code | T20 | RR-blazor-13 |

### Generator, analyzers and cloning

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T24 | Check every state class, including those with an intermediate base | - | RR-generator-04, RR-generator-12, RR-generator-13, RR-plus-12 |
| T25 | Close the gaps in the action rules | - | RR-generator-02, RR-generator-05, RR-generator-07, RR-generator-10 |
| T26 | Report every generation failure, and match `[PersistentState]` exactly | - | RR-generator-08, RR-generator-03 |
| T27 | Share the duplicated generator helpers and correct four Design regions | T25, T26 | RR-generator-06, RR-generator-09, RR-generator-11 |
| T28 | Fix five cloning edge cases and test the trusted assembly list | - | RR-clone-01, RR-clone-02, RR-clone-03, RR-clone-04, RR-clone-05, RR-clone-09 |
| T29 | Share immutable objects instead of copying them on every action | T28 | RR-clone-06 |
| T30 | Describe each collection kind in one place, and merge duplicate clone code | T28, T29 | RR-clone-07, RR-clone-08 |

### Plus, Policies and package boundaries

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T31 | Keep the route stack in step with the current page | T7 | RR-plus-03, RR-plus-04, RR-plus-08, RR-plus-17 |
| T32 | Delete timers | Q1 | RR-plus-09, RR-plus-10, RR-plus-17 |
| T33 | Tidy the rest of Plus | T31, T32 | RR-plus-06, RR-plus-13, RR-plus-17, RR-plus-18 |
| T34 | In Copic: replace the four policies with the analyzers | Q2, T24, T25 and a State release with them | RR-plus-16 |
| T35 | Retire the Policies package | Q2, T24, T25, T34 | RR-plus-16, RR-plus-11 |
| T36 | Move code that only Blazor or Plus uses out of core | Q2, T13, T23, T26, T35 | RR-x-08 |

### Build and release

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T37 | Run the unit and packaging tests against the Release build | - | RR-delivery-05 |
| T38 | Collect coverage from the unit suites | Q3, T37 | RR-delivery-06 |
| T39 | Publish debug symbols, remove local paths, and pack only once | - | RR-delivery-02, RR-delivery-04, RR-delivery-09 |
| T40 | Fail when a package contains an unexpected file | T5, T6, T39 | RR-delivery-11 |
| T41 | Run CI for every file that can ship, and delete old package refs | - | RR-delivery-08, RR-delivery-12 |
| T42 | Delete leftover scripts, tools and settings | Q4 (`docfx` only) | RR-delivery-03, RR-delivery-10, RR-delivery-13 |

### Samples, test app and documentation

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T43 | Make all five tutorials work when followed | T1, T4 | RR-consumers-01 |
| T44 | Make `verify-samples` start the samples and fail on missing ones | T1, T4, T6 | RR-delivery-07, RR-x-05 |
| T45 | Test or delete the test app pages that no test opens, and delete unused files | T9, T20 | RR-consumers-04, RR-consumers-05 |
| T46 | Correct the readme, `claude.md` and overview pages | T6, T42 | RR-consumers-06 |

## Task details

`core/` stands for `source/timewarp-state/`, `plus/` for `source/timewarp-state-plus/`, and `blazor/` for `source/timewarp-state-blazor/`. `findings.md` links the evidence and exact lines for each ID. For a Revise row, the
text in `disposition.md` replaces the fix in the boundary file.

### T1. Let an app use Plus without persistence

Make `IPersistenceService` optional in the handler of `plus/features/persistence/load-persistent-state-request.cs`. Today the container checks every handler in Development, so samples 02 and 03 should fail at startup.

**Done when:** a host that references Plus, and does not call `AddTimeWarpStatePersistence()`, starts in Development.

### T2. Give each end-to-end run its own server and port

- Pick a free port per run and pass it as `SutPort`. Remove the fixed 7011 from `tests/test-app/test-app-client/program.cs:69`.
- Count the server as ready only when its own output says that it is listening. Fail when its process has exited.

**Done when:** `SutHost` refuses a port that another process already answers on. Until then, two worktrees that run `dev ci` at once can record a pass for the wrong build.

### T3. Keep the `?` on parameters of generated action methods

Add the nullable annotation to the signature text in `action-set-constructor-parser.cs:142,190`. Leave the `typeof` text alone.

**Done when:** a caller can pass `null` to a `string?` parameter without a warning.

### T4. Make both sample 00 hosts respond to clicks outside Development

Copy the static asset setup of sample 04 into the server and auto hosts, and into both tutorials.

### T5. Stop shipping `tsconfig.json` and TypeScript sources

- Set `Pack="false"` on the content item, and delete the target that tried to remove the file.
- Move the TypeScript sources out of `wwwroot`, turn off `declaration`, and delete `wwwroot/types`.

**Done when:** a packed `TimeWarp.State.Blazor` holds no `contentFiles/` entry and no `.ts` file.

### T6. Delete the packaged State viewer (task 189)

`TimeWarp.DevTools.State` in `timewarp-dev-tools` replaces it. The deletion removes the 11 other findings in this row, so none of them needs a fix here.

**Add to the card of task 189:**

- Sample 04's AppHost starts this viewer. It needs another way to show spans, such as the Aspire dashboard. The retirement plan in task 176 does not allow a reference to `TimeWarp.DevTools.*` here.
- The exporter tests post to the viewer's test server. They need a small stand-in endpoint. T15 uses it too.

**If the deletion will wait:** fix RR-channel-06 first. The viewer in sample 04 accepts connections from other machines without sign-in. Give it the full loopback URL and test the binding.

The replacement viewer has some of the same faults. They are filed in `timewarp-dev-tools` as tasks 044, 045 and 047.

### T7. Register `RouteState` as transient

Use `TryAddTransient` in `plus/extensions/service-collection-extensions.cs:25`. `RouteStackLocationReconciler` stays scoped. Test with a reset before the first routing action, then check the token that the generated `PushRouteInfo` passes. `ChangeRoute` ignores
its token, so it cannot show the fault.

### T8. Keep one store entry per state

- Replace the four dictionaries in `core/store/store.cs:30-37` with one private entry per state. The entry holds the instance, the lock, the token source and the initialization task.
- Dispatched actions get the entry's token, so `RemoveState` and `Reset` cancel actions that are already running.
- The store disposes the live state on removal and at the end of its scope. Keep creating states through the container.
- Keep `IsDisposed` out of the clone. Otherwise a clone of a disposed state is never disposed.

Test with the real store: removal while an action runs, and an initialization that fails. A small leak stays, because the container holds each first instance until the scope ends.

### T9. Make loading and saving report their outcome

- Return a closed enum from the load: loaded, nothing stored, storage not available, unreadable. The save reads it.
  - Not available (prerender): no error and no save.
  - Unreadable: log an error, and copy the raw text to a second key before the first save.
- Catch and log around the save, and per subscriber in the render loop. Then a full browser storage or a throwing render check no longer undoes the action.
- Write the rule in the Design region of `core/assembly-marker.cs`: work after `next` must not throw.
- Delete the unreachable catch in `state-initialization-pre-processor.cs`, and wait for the load when the first action creates the state (RR-core-05).

**Tests:** add an in-memory storage double to `tests/client-integration-tests/`. Cover an entry that cannot be parsed, a storage service that throws, and three subscribers where the second throws. Add an end-to-end test for `ServerSidePersistenceTestPage`.

### T10. Stop re-creating a removed state

Add two store operations: one finds a state and returns null when there is none, and one replaces the live instance only if it is still the expected one. Rollback uses the second. Telemetry and the save use the first, and the save is skipped for a removed state. T17
sends the removal to the viewer.

### T11. Announce a state loaded from storage

- Publish one notification after a successful load. Declare it in core, next to `StateInitializedNotification`, because Blazor and Telemetry do not reference Plus.
- Blazor re-renders on it. Telemetry records a snapshot, which today is missing only after an explicit reload.
- Delete waits that exist only to refresh the display. Keep waits that make the first displayed value the loaded one.
- Delete the fallback to old storage keys, and the text in sample 05 that explains it. Two states with the same short name can load each other's data through it. Entries saved under old keys are lost.

### T12. Handle a store reset while a tracked action runs

A completion that started before the reset is ignored. A real mismatch still reports the intended message, built with `string.Join`. Returning early for every empty list would hide real mismatches. Test an empty list and one that a new action has filled again.

### T13. Correct wrong names in core and delete its unused code

- Pass `typeof(TRequest)`, so `ExceptionNotification.RequestName` holds the request.
- Give events 202 and 705 their own names.
- Delete `GetComponentOrder` and the items listed under RR-core-11.
- Correct the Design region of the no-Blazor test: the package allow-list test is the one that catches an unused reference.
- Add table-driven tests that record how catalog arguments are converted. Do not change the conversion.

### T14. Report a state change only when the data changed

Build one copy of the JSON options for telemetry, with a modifier that leaves out `State<T>.Guid`, and read type information from it with `TryGetTypeInfo`. Do not put `[JsonIgnore]` on `Guid`, because stored states restore it. Test an action that changes nothing through
the real transaction. Use an isolated host, because adding telemetry to `test-app-client` changes the app that the end-to-end tests run.

### T15. Make sending to the viewer reliable

- Retry the manifest in the background for a short, limited time. Startup then no longer waits for it.
- Wrap each server export in `SuppressInstrumentationScope`.
- Split a batch by size before sending, and keep the byte limit beside `IngestSchema`. Task 048 in `timewarp-dev-tools` asks for this too.
- Log the first failure with its status or exception, then stay quiet until sending works again. A normal shutdown logs nothing.

### T16. Define the endpoint names and URL rules once

- One file in Export holds the variable name, the discovery path, the http(s) check and the URL builder. Wasm links it, as it already links others. Each reader keeps its own way to fail.
- Delete the unused Wasm registration method and assembly marker, and the second filter in the server exporter. Keep the environment fallback.

### T17. Send the full state name, the reason for a missing snapshot, and removals

- Send the full type name in its own tag, and delete the `InspectorState` name filter.
- Send why a snapshot is missing, from a closed set: option off, no type information, serialization failed, unchanged.
- Send an event when states are removed.

Plan the three together, so that `IngestSchema.CurrentVersion` goes up at most once. A viewer refuses a version newer than its own, so publish T19 before a host takes a State release with a higher version.

### T18. Decide how telemetry records a cancelled action

- Write the rule in the telemetry Design region. Proposed: a cancelled request gets a tag and no error, and an unrelated timeout stays an error. `IsCancellationRequested` alone cannot tell them apart.
- Correct the readme and comments: exception data is still sent when snapshots are off, a skipped snapshot is logged at Debug level, there are two ingest routes, and there is a browser exporter.

### T19. In `timewarp-dev-tools`: read the new telemetry data

Show the full name, one message per reason, and removed states. Task 045 there covers part of the "no change" message. Add `WithHttpHealthCheck` where the viewer resource is created. That part needs nothing from here and can go first.

### T20. Replace the six render flags with one stored reason

- Store one pending reason. A subscription reason must survive the `ReRender()` call that follows it.
- The parameter veto ends when the synchronous call returns its task, also after an exception.
- Remove each `RenderReason` value that cannot be observed, or give it a meaning that a test can see.
- Read private cascading parameters too. That is a separate cause (RR-blazor-03).

Update the sample 06 page, which describes today's reasons. Test a rejected trigger followed by an ordinary event.

### T21. Fix the base components

- `TimeWarpStateInputComponent`: override `Dispose(bool)` instead of listing `IDisposable` again, and count ids by name, so two generic inputs never share one.
- Store the cancellation token once, so reading it after disposal does not throw.
- In `Subscriptions.Add`, check for the key before building the entry. Delete `timewarp-state-component.md` and correct the Design example.

### T22. Correct the JavaScript interop messages

- Finish the error text: add `<TimeWarpJavaScriptInterop />`, and wait for the first interactive render.
- Await the action, then log "Request Handled".
- Delete the log line that prints each payload, and rebuild the script. Keep `logger.js`, because two other repositories import it.

### T23. Delete obsolete Blazor code

Delete the old render-subscription types, the JSON request templates, the empty exception constructor and the unreachable branch. Move `RenderModeDisplay` to the test app. Keep `RegisterRenderTriggerCondition` and `ShouldReRender<TState>`, because Copic calls them. Check a
trimmed publish before deleting the warning lists.

### T24. Check every state class

- TWS0009 requires a public constructor on every concrete state, and rejects parameter types that the container cannot supply, such as `Guid` or an enum.
- TWS0010 and TWS0011 walk the whole base chain, so states with an intermediate base are checked.
- Correct the TWS0009 text in the same change, and correct or delete the TWS0001 page.

These rules can report new errors in org repos. Build `timewarp-architecture` and Copic against a local package before releasing.

### T25. Close the gaps in the action rules

- TWS0001 uses `AllInterfaces`.
- TWS0002 also looks inside a `[Reducer]` method.
- Report the reason when a `[CatalogAction]` is dropped. An existing test expects silence and changes.
- Delete the three lookups for types that no longer exist, and `GetParameters`.

### T26. Report every generation failure

Report TWSG003 for each recognized action set, whatever its shape. Bind `[PersistentState]` by its full name. Report a `Load` that could not compile. Keep generating class overloads with a different signature.

### T27. Share the duplicated generator helpers

- One helper each for removing the `ActionSet` suffix, `IsPartial`, the state interface name and the partial type header. Each placement check keeps its own limits.
- Use Mediator's request reader and delete the copy. If Mediator does not expose it, port its accessible-candidate lookup.
- Correct the four Design regions about reruns, and carry clone diagnostics as plain data.

### T28. Fix five cloning edge cases

| Case | Fix |
|------|-----|
| A copy constructor is called with null | Leave same-type, single-parameter constructors out of the candidates |
| A cycle through an immutable or frozen collection throws | Look in the map again just before adding |
| A member that a reference assembly omits is lost | Read the implementation assembly |
| A cloned `ReadOnlyDictionary` loses its comparer | Clone the wrapped dictionary and wrap the clone |
| Event subscribers are dropped, but the Design region says they are copied | Keep the behavior and correct the text |

Trust only `TimeWarp.State` and `timewarp-state-plus`, and test every field of both base classes. No org repo was found with the first five triggers.

### T29. Share immutable objects

Share a sealed type only when every instance field in its hierarchy is visible, read-only and shareable. Keep recursive types cloned. A reference assembly is not proof, which is why T28 comes first. Test one shared type and one with a hidden mutable field.

**Measure first:** the filter box in `timewarp-dev-tools` copies its whole repository map on every keystroke. The time was never measured.

### T30. Describe each collection kind in one place

One table row per kind, with required members. Merge the two construction emitters, and keep the fallback to the constructor accessor. The golden file must not change.

### T31. Keep the route stack in step with the current page

- Leave one constructor for the container, the one that needs the reconciler. A host that forgets `AddTimeWarpStateRouting()` then gets a clear error.
- Record the route when the URL or the title changes. `GoBack` first compares the top entry with the current address.
- Read the address and the title in one script call, and discard a stale result before changing the stack.
- Then delete the page notifier.

**Affects `timewarp-architecture`:** it never calls `AddTimeWarpStateRouting()`, so it must add that call when it upgrades.

### T32. Delete timers (Q1)

Delete `plus/features/timers/`, its tests and its readme. RR-plus-09 and RR-plus-10 then need no fix. If timers stay, let an action opt out of counting as activity, and pass the existing synchronization context to each clone.

### T33. Tidy the rest of Plus

- `ShortHash` returns the first seven characters, so Git can look it up. A test in `timewarp-architecture` expects the last six and must change when it upgrades.
- `TimeWarpCacheableState` clears its cache key and then asks the derived state to clear its data. Derived states in `timewarp-architecture` and Copic need an edit.
- Delete the unused cache interface, the unread assembly attribute, the template tests and the duplicate package setting. Before deleting `go-back-repro-tests.cs`, keep its exact-depth and single-entry cases.
- Correct the readme texts and comments listed under RR-plus-18.
- **Keep** `download-file.js` and `theme/`. Two hosts import the first, and backlog task 110 plans to finish the second.

Task 187 edits the same `assembly-extensions.cs`. Do one after the other.

### T34. In Copic: replace the four policies (Q2)

Copic runs four policies in its architecture tests, with version 11.0.0-beta.83 of the package. When it moves to a State release with T24 and T25, delete those tests and rely on the analyzers.

### T35. Retire the Policies package (Q2)

- Compare each policy with the analyzers. Move every rule worth keeping, such as public handlers in a library, into an analyzer with a failing example.
- Delete the package, `tests/test-app-architecture-tests/` and the policy tests of Plus.

If the package stays, add a library mode to the action-set policy, and reject parameter types that the container cannot supply.

### T36. Move code out of core (Q2)

- `PersistentStateAttribute`, `PersistentStateMethod` and `IPersistenceService` go to Plus.
- `Subscriptions`, `ITimeWarpStateComponent` and their event ids go to Blazor. The five `Subscriptions_*` ids move too.
- Keep the namespaces, so `timewarp-architecture` needs no source change. Then delete the `InternalsVisibleTo` grant to Blazor.

Task 188 looks at using core without Blazor. This move makes core smaller for it.

### T37. Run the tests against the Release build

Find the suites by their Fixie reference and run them with `--configuration Release --no-build`. `dev test` alone must still build first. Leave the end-to-end clean step as it is.

### T38. Collect coverage from the unit suites (Q3)

The collector sees only the end-to-end test assembly today, so the report says nothing about the product. Collect from the suites of T37 instead.

### T39. Publish debug symbols and remove local paths

- Embed the symbols in the DLLs and delete the separate symbol settings.
- Set `ContinuousIntegrationBuild` in `dev pack`, so no DLL contains a local folder name.
- Delete the automatic packing and its `=false` overrides.

**Done when:** the package test finds embedded symbols and no worktree path in every packed library DLL. That includes the three analyzer DLLs inside `TimeWarp.State`.

### T40. Fail when a package contains an unexpected file

Check each entry against an allowed list, with patterns for names that change. Keep the parser fixtures.

### T41. Run CI for every file that can ship

- Add `.editorconfig`, `BannedSymbols.txt`, `.config/**` and `.tools/**` to the push filter, and test the filter against the release guard's list. Do not switch to `paths-ignore`.
- Name the manual workflow run in the release error message.
- Delete old `dev ci` package refs by age, across the whole namespace.

### T42. Delete leftover scripts, tools and settings

- Delete `build.cs`, `clean.cs`, `package.cs` and `run-test-app.cs` in `scripts/`, with `ReadPackageId` and the two lines in `claude.md` that name scripts.
- Delete the five unused local tools. `docfx` waits for Q4.
- From RR-delivery-13, delete the solution filter, the inert rule lines and the duplicate version reader. Remove the `FileVersion` override together with the `CS7035` entry. Keep the Chromium reader and the optional tool files.

### T43. Make all five tutorials work when followed

Take the code from the compiled samples instead of keeping a copy. Correct the install steps, versions and links. **Done when:** following each tutorial in an empty folder gives a working app.

### T44. Make `verify-samples` start the samples

- Fail when the samples folder, the packaged consumer or the trimmed-publish sample is missing.
- Run samples 07 and 09 and use their exit codes.
- Start each server sample in Production and request the page and `blazor.web.js`. Open the WebAssembly samples in the browser that the end-to-end stage installs.

### T45. Test or delete the unopened test app pages

T9 covers `ServerSidePersistenceTestPage`. Decide the other seven one by one. For render decisions, test either these pages or sample 06, and delete the other set. Then delete the four analyzer fixtures, the three unused types with their import, the `UseHttp` property
and the old reports. Keep the JavaScript bridge in sample 03, the Bootstrap files and the documentation images.

### T46. Correct the readme, `claude.md` and overview pages

Fix the lines listed under RR-consumers-06, and remove the Mediator version from prose. Write the package list after T6. If T35 lands later, it updates the list again.

## Suggested order

1. **Now:** T1 to T5, and T6 with its card corrected.
2. **Next:** T7 to T12, then T14, T15, T31, T39 and T43.
3. **After that:** T17 with T19, T20, T24, T29, T37, T40, T41, T44.
4. **When there is time:** the rest. T21, T25, T26 and T28 mostly fix cases that no org repo was found to have.

T34 and T35 wait for Q2 and for a release. This list does not ask for one.

**Tasks that edit the same files.** Run these one after another:

| Area | Tasks |
|------|-------|
| `core/store/store.cs` | T8, T9, T10, T13 |
| Persistence in Plus | T1, T9, T10, T11, T36 |
| `core/subscriptions.cs`, `core/event-ids.cs` | T9, T13, T21, T23, T36 |
| `state-snapshot-recorder.cs`, `telemetry-behavior.cs` | T10, T14, T17, T18 |
| `timewarp-state-component.*` | T20, T21, T23 |
| `timewarp-state-blazor.csproj` | T5, T23 |
| `action-set-constructor-parser.cs` | T3, T25 |
| `source/Directory.Build.props`, `pack-command.cs` | T37, T39, T42 |
| `claude.md` | T42, T46 |

## Tasks outside this repository

| Repository | Change | Comes from |
|------------|--------|------------|
| `timewarp-dev-tools` | T19. Its own tasks 044, 045, 047 and 048 overlap with T6, T15 and T17 | above |
| Copic | T34, and the cacheable states when it upgrades past T33 | above |
| `timewarp-architecture` | When it upgrades: add `AddTimeWarpStateRouting()` (T31), change the `ShortHash` test and the cacheable states (T33) | no own task until a release has these changes |

Status: complete
